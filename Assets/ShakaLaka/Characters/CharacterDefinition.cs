using System;

namespace ShakaLaka.Characters
{
    /// <summary>
    /// One curated character. Field names match the take-home schema in docs/ASSET_POLICY.md
    /// so the JSON in StreamingAssets/Characters/catalog.json is readable by a person.
    /// JsonUtility needs public fields, not properties.
    /// </summary>
    [Serializable]
    public sealed class CharacterDefinition
    {
        public string id;
        public string displayName;
        public string file;
        public string sourceUrl;
        public string author;
        public string license;
        public string licenseUrl;
        public bool attributionRequired;
        public string attributionText;
        public bool rigged;
        public string[] animations;
        public string idleAnimation;
        public int triangleCount;
        public int fileBytes;

        public string Id
        {
            get { return string.IsNullOrEmpty(id) ? string.Empty : id.Trim(); }
        }

        public string FileName
        {
            get { return string.IsNullOrEmpty(file) ? string.Empty : file.Trim(); }
        }

        public string DisplayNameOrId
        {
            get { return string.IsNullOrWhiteSpace(displayName) ? Id : displayName.Trim(); }
        }

        public bool HasAnimations
        {
            get { return animations != null && animations.Length > 0; }
        }

        /// <summary>
        /// A character may only ship if it has an id, a self-contained .glb file name, a licence,
        /// and an attribution trail. This is the machine-readable half of the asset policy.
        /// </summary>
        public bool TryValidate(out string error)
        {
            error = null;

            string safeId = Id;
            if (string.IsNullOrEmpty(safeId))
            {
                error = "id is missing";
                return false;
            }

            if (!IsSafeId(safeId))
            {
                error = "id '" + safeId + "' may only use letters, digits, '-' and '_'";
                return false;
            }

            string fileName = FileName;
            if (string.IsNullOrEmpty(fileName))
            {
                error = "file is missing";
                return false;
            }

            if (!fileName.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
            {
                error = "file '" + fileName + "' must be a binary .glb";
                return false;
            }

            if (fileName.IndexOf('/') >= 0 || fileName.IndexOf('\\') >= 0 || fileName.IndexOf("..", StringComparison.Ordinal) >= 0)
            {
                error = "file '" + fileName + "' must be a bare file name inside StreamingAssets/Characters";
                return false;
            }

            if (string.IsNullOrWhiteSpace(license))
            {
                error = "license is missing - every character needs a recorded licence (docs/ASSET_POLICY.md)";
                return false;
            }

            if (string.IsNullOrWhiteSpace(sourceUrl) && string.IsNullOrWhiteSpace(author))
            {
                error = "record at least a sourceUrl or an author";
                return false;
            }

            if (fileBytes < 0)
            {
                error = "fileBytes cannot be negative";
                return false;
            }

            if (triangleCount < 0)
            {
                error = "triangleCount cannot be negative";
                return false;
            }

            return true;
        }

        private static bool IsSafeId(string value)
        {
            if (value.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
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
