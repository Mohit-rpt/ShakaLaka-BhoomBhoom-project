using System;
using System.Globalization;

namespace ShakaLaka.Release
{
    /// <summary>
    /// Version rules for a store upload. A version name is shown to people; a version code is the
    /// integer Google Play uses to decide which upload is newer. Both are checked here rather than
    /// trusted, because a build with a bad code wastes an upload slot that cannot be reused.
    /// </summary>
    public static class ReleaseVersion
    {
        /// <summary>Google Play's documented upper bound for a version code.</summary>
        public const int MaximumVersionCode = 2100000000;

        /// <summary>
        /// Accepts one to three dot-separated numbers, each with no sign or leading zero beyond
        /// "0". Example: 1.0.0, 1.2, 3. Play shows this string, so a pre-release suffix would be
        /// confusing on a store and is refused.
        /// </summary>
        public static bool IsValidVersionName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            string[] parts = value.Trim().Split('.');
            if (parts.Length < 1 || parts.Length > 3)
            {
                return false;
            }

            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length == 0 || part.Length > 4)
                {
                    return false;
                }

                for (int c = 0; c < part.Length; c++)
                {
                    if (part[c] < '0' || part[c] > '9')
                    {
                        return false;
                    }
                }

                if (part.Length > 1 && part[0] == '0')
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// A code must be positive, inside Play's bound, and greater than the last uploaded code.
        /// A previous code of zero means "not known", which is allowed for a first release.
        /// </summary>
        public static bool IsValidVersionCode(int versionCode, int previousVersionCode)
        {
            if (versionCode < 1 || versionCode > MaximumVersionCode)
            {
                return false;
            }

            return previousVersionCode <= 0 || versionCode > previousVersionCode;
        }

        public static int ParseVersionCode(string value)
        {
            int parsed;
            if (!string.IsNullOrWhiteSpace(value)
                && int.TryParse(value.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }

            return -1;
        }

        public static string Describe(int versionCode)
        {
            return versionCode > 0
                ? versionCode.ToString(CultureInfo.InvariantCulture)
                : "unknown";
        }
    }
}
