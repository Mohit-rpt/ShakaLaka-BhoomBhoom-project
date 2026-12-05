using System;

namespace ShakaLaka.AI
{
    public enum RecognitionStatus
    {
        /// <summary>A confident match the backend and catalog both agree on.</summary>
        Matched = 0,
        /// <summary>A match below this client's threshold; show it as a question.</summary>
        LowConfidence = 1,
        /// <summary>The backend answer could not be matched to an installed character.</summary>
        Unrecognized = 2,
        /// <summary>The upload was rejected; ask the child to draw again.</summary>
        InvalidDrawing = 3,
        /// <summary>Too many requests for now.</summary>
        RateLimited = 4,
        /// <summary>No usable answer: backend missing, failing, or not yet configured.</summary>
        Unavailable = 5
    }

    /// <summary>
    /// What the rest of the app consumes. Always produced, never thrown: every failure has
    /// a status, a child-facing message and, when possible, a fallback character to show.
    /// </summary>
    public sealed class RecognitionOutcome
    {
        public RecognitionStatus Status { get; internal set; }
        public Characters.CharacterDefinition Character { get; internal set; }
        public float Confidence { get; internal set; }
        public string Label { get; internal set; }
        public string[] AlternativeCharacterIds { get; internal set; }
        public string Message { get; internal set; }
        public bool IsFallback { get; internal set; }
        public RecognitionFailure Failure { get; internal set; }
        public int HttpStatus { get; internal set; }
        public string RequestId { get; internal set; }
        public int Attempts { get; internal set; }
        public string TechnicalDetail { get; internal set; }

        public bool HasCharacter
        {
            get { return Character != null; }
        }

        public bool ShouldOfferCharacter
        {
            get
            {
                return Status == RecognitionStatus.Matched
                    || Status == RecognitionStatus.LowConfidence
                    || (Status == RecognitionStatus.Unavailable && HasCharacter);
            }
        }

        /// <summary>
        /// A character reopened from a saved creation. No recognition took place, so this is a
        /// full match with no confidence question and no failure; it exists so the preview can
        /// show a saved creature without inventing a network answer.
        /// </summary>
        public static RecognitionOutcome FromSavedCharacter(
            Characters.CharacterDefinition character,
            string label)
        {
            return new RecognitionOutcome
            {
                Status = RecognitionStatus.Matched,
                Character = character,
                Confidence = 1f,
                Label = string.IsNullOrWhiteSpace(label)
                    ? (character != null ? character.DisplayNameOrId : null)
                    : label.Trim(),
                Message = RecognitionMessages.Matched
            };
        }

        public override string ToString()
        {
            return "RecognitionOutcome(" + Status + ", character=" +
                (Character != null ? Character.Id : "none") + ", confidence=" + Confidence +
                ", failure=" + Failure + ", http=" + HttpStatus + ", attempts=" + Attempts + ")";
        }
    }

    /// <summary>Friendly, short, child-facing copy. One place so wording stays consistent.</summary>
    public static class RecognitionMessages
    {
        public const string Matched = "Look what you drew!";
        public const string LowConfidence = "Is this your creature?";
        public const string Unrecognized = "We could not tell what that is yet. Try drawing it bigger with a darker colour.";
        public const string InvalidDrawing = "That drawing did not come through. Let us draw it again.";
        public const string RateLimited = "That is a lot of drawings at once! Let us wait a moment.";
        public const string Unavailable = "The drawing helper is not here right now. Here is a friend you can play with.";
        public const string UnavailableNoCharacters =
            "The drawing helper is not here right now, and no friends are installed yet. Ask a grown-up to add one.";
        public const string CatalogMismatch = "The drawing helper saw something we do not have yet. Try another drawing.";
    }
}
