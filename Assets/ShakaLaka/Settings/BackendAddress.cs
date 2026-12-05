using System;
using ShakaLaka.Core;

namespace ShakaLaka.Settings
{
    /// <summary>
    /// Checks the address of the drawing helper before it is saved. Pure string work, so a child
    /// mistyping "192.168.1.5" can be told exactly what to add without a device, and a saved
    /// address can never make the app send a request somewhere it cannot be.
    /// </summary>
    public static class BackendAddress
    {
        public static string Default
        {
            get { return BackendDefaults.BaseUrl; }
        }

        /// <summary>
        /// Trims spaces and trailing slashes and accepts only an absolute http(s) address with a
        /// host. Query strings and fragments are refused: the helper has one fixed API path.
        /// </summary>
        public static bool TryNormalize(string input, out string normalized, out string error)
        {
            normalized = null;
            error = null;

            string trimmed = (input ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                error = "Type the address of the drawing helper first.";
                return false;
            }

            if (trimmed.IndexOf(' ') >= 0)
            {
                error = "The address cannot contain spaces.";
                return false;
            }

            while (trimmed.EndsWith("/", StringComparison.Ordinal) && trimmed.Length > 1)
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1);
            }

            Uri uri;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out uri))
            {
                error = "That does not look like a web address. Try something like http://192.168.1.20:8080";
                return false;
            }

            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            {
                error = "The address must start with http:// or https://";
                return false;
            }

            if (string.IsNullOrEmpty(uri.Host))
            {
                error = "The address needs a computer name or IP address.";
                return false;
            }

            if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            {
                error = "Leave off anything after the address.";
                return false;
            }

            normalized = trimmed;
            return true;
        }
    }
}
