using System;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Client settings. Values are clamped rather than trusted, so a bad settings screen
    /// cannot produce a request that hangs forever or a threshold outside 0..1.
    /// </summary>
    public sealed class RecognitionOptions
    {
        public const int DefaultTimeoutSeconds = 20;
        public const float DefaultMinimumConfidence = 0.4f;
        public const string DefaultLocale = "en";

        public RecognitionOptions()
        {
            BaseUrl = RecognitionSettings.DefaultBaseUrl;
            TimeoutSeconds = DefaultTimeoutSeconds;
            MinimumConfidence = DefaultMinimumConfidence;
            Locale = DefaultLocale;
            RetryOnNetworkError = true;
        }

        /// <summary>Where the backend lives, e.g. http://192.168.1.20:8080.</summary>
        public string BaseUrl { get; set; }

        /// <summary>Per-attempt timeout. The contract fixes this at 20 seconds.</summary>
        public int TimeoutSeconds { get; set; }

        /// <summary>Below this, a match is shown as a question rather than an answer.</summary>
        public float MinimumConfidence { get; set; }

        public string Locale { get; set; }

        /// <summary>One retry, and only when no HTTP response arrived at all.</summary>
        public bool RetryOnNetworkError { get; set; }

        public RecognitionOptions Normalised()
        {
            if (TimeoutSeconds < 1)
            {
                TimeoutSeconds = DefaultTimeoutSeconds;
            }
            else if (TimeoutSeconds > 120)
            {
                TimeoutSeconds = 120;
            }

            if (MinimumConfidence < 0f)
            {
                MinimumConfidence = 0f;
            }
            else if (MinimumConfidence > 1f)
            {
                MinimumConfidence = 1f;
            }

            if (string.IsNullOrWhiteSpace(Locale))
            {
                Locale = DefaultLocale;
            }

            if (string.IsNullOrWhiteSpace(BaseUrl))
            {
                BaseUrl = RecognitionSettings.DefaultBaseUrl;
            }

            return this;
        }
    }

    /// <summary>
    /// A network error is the only thing worth retrying: a 4xx or 5xx would fail the same
    /// way twice, and a timeout already spent 20 seconds.
    /// </summary>
    public static class RecognitionRetryPolicy
    {
        public static bool ShouldRetry(RecognitionResponse response)
        {
            return response != null
                && !response.HasHttpResponse
                && response.TransportFailure == RecognitionFailure.Network;
        }
    }
}
