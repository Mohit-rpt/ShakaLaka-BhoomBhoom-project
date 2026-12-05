using System;
using System.Collections.Generic;

namespace ShakaLaka.Release
{
    /// <summary>
    /// The names of the environment variables the signed build reads. Secrets stay in the
    /// environment (or the CI secret store) and are never written into the project, a log line or
    /// the command that starts Unity.
    /// </summary>
    public static class ReleaseSigning
    {
        public const string KeystorePathVariable = "SHAKALAKA_KEYSTORE_PATH";
        public const string KeystorePasswordVariable = "SHAKALAKA_KEYSTORE_PASSWORD";
        public const string KeyAliasVariable = "SHAKALAKA_KEY_ALIAS";
        public const string KeyPasswordVariable = "SHAKALAKA_KEY_PASSWORD";
        public const string VersionNameVariable = "SHAKALAKA_VERSION_NAME";
        public const string VersionCodeVariable = "SHAKALAKA_VERSION_CODE";
        public const string PreviousVersionCodeVariable = "SHAKALAKA_PREVIOUS_VERSION_CODE";
        public const string PrivacyPolicyUrlVariable = "SHAKALAKA_PRIVACY_POLICY_URL";
        public const string ContactEmailVariable = "SHAKALAKA_CONTACT_EMAIL";

        /// <summary>All four signing values are needed; a missing one is a blocked release.</summary>
        public static bool IsComplete(
            string keystorePath,
            string keystorePassword,
            string keyAlias,
            string keyPassword)
        {
            return !string.IsNullOrWhiteSpace(keystorePath)
                && !string.IsNullOrWhiteSpace(keystorePassword)
                && !string.IsNullOrWhiteSpace(keyAlias)
                && !string.IsNullOrWhiteSpace(keyPassword);
        }

        /// <summary>Lists what is missing by variable name only, never by value.</summary>
        public static IReadOnlyList<string> Missing(
            string keystorePath,
            string keystorePassword,
            string keyAlias,
            string keyPassword)
        {
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(keystorePath))
            {
                missing.Add(KeystorePathVariable);
            }

            if (string.IsNullOrWhiteSpace(keystorePassword))
            {
                missing.Add(KeystorePasswordVariable);
            }

            if (string.IsNullOrWhiteSpace(keyAlias))
            {
                missing.Add(KeyAliasVariable);
            }

            if (string.IsNullOrWhiteSpace(keyPassword))
            {
                missing.Add(KeyPasswordVariable);
            }

            return missing;
        }

        /// <summary>
        /// A public privacy policy must be hosted over HTTPS. An http or local address cannot be
        /// opened by a reviewer or a parent on another device.
        /// </summary>
        public static bool IsPublicPolicyUrl(string value)
        {
            Uri uri;
            return !string.IsNullOrWhiteSpace(value)
                && Uri.TryCreate(value.Trim(), UriKind.Absolute, out uri)
                && uri.Scheme == Uri.UriSchemeHttps
                && !string.IsNullOrEmpty(uri.Host)
                && uri.Host != "localhost"
                && uri.Host != "127.0.0.1";
        }
    }
}
