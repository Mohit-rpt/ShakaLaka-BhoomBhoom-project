using System;
using System.Globalization;

namespace ShakaLaka.Creations
{
    /// <summary>
    /// One saved creation, as written to metadata.json. It stores the drawing's file name (always
    /// "drawing.png", written by the store), the character the child met, and when it was made.
    /// JsonUtility needs public fields, not properties, so the fields are the on-disk schema.
    /// </summary>
    [Serializable]
    public sealed class CreationRecord
    {
        public const int CurrentVersion = 1;
        public const string MetadataFileName = "metadata.json";
        public const string DrawingFileName = "drawing.png";

        public int version;
        public string id;
        public string createdUtc;
        public string characterId;
        public string characterName;
        public string drawingFile;

        /// <summary>When it was made, or <see cref="DateTime.MinValue"/> when unreadable.</summary>
        public DateTime CreatedUtc
        {
            get
            {
                DateTime parsed;
                if (DateTime.TryParse(
                        createdUtc,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out parsed))
                {
                    return parsed.ToUniversalTime();
                }

                return DateTime.MinValue;
            }
        }

        /// <summary>What the list calls the creature; never empty.</summary>
        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(characterName))
                {
                    return characterName.Trim();
                }

                if (!string.IsNullOrWhiteSpace(characterId))
                {
                    return characterId.Trim();
                }

                return "Your creature";
            }
        }

        /// <summary>
        /// A record may only be listed when it has a safe id, a character and a readable date.
        /// The drawing file is not read from here: the store always uses DrawingFileName, so a
        /// hand-edited metadata file cannot point outside its folder.
        /// </summary>
        public bool TryValidate(out string error)
        {
            error = null;

            if (version != CurrentVersion)
            {
                error = "unsupported creation version " + version;
                return false;
            }

            if (!CreationId.IsValid(id))
            {
                error = "id '" + (id ?? string.Empty) + "' is not a safe folder name";
                return false;
            }

            if (string.IsNullOrWhiteSpace(characterId))
            {
                error = "characterId is missing";
                return false;
            }

            if (CreatedUtc == DateTime.MinValue)
            {
                error = "createdUtc '" + (createdUtc ?? string.Empty) + "' is not a date";
                return false;
            }

            return true;
        }
    }
}
