using System;
using ShakaLaka.Core;

namespace ShakaLaka.Creations
{
    /// <summary>
    /// Ids double as folder names under persistentDataPath, so they are checked before any path is
    /// built. Letters, digits, '-' and '_' only: an id can never escape the creations folder.
    /// </summary>
    public static class CreationId
    {
        public const int MaxLength = 64;

        /// <summary>Sortable, time-based id: 20261204-070500-ab12cd.</summary>
        public static string New()
        {
            return ShakaLakaPaths.NewCreationId();
        }

        public static bool IsValid(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Length > MaxLength)
            {
                return false;
            }

            if (id[0] == '.')
            {
                return false;
            }

            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                bool allowed =
                    (c >= 'a' && c <= 'z') ||
                    (c >= 'A' && c <= 'Z') ||
                    (c >= '0' && c <= '9') ||
                    c == '-' ||
                    c == '_';

                if (!allowed)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
