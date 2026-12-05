using ShakaLaka.AI;

namespace ShakaLaka.App
{
    /// <summary>What the preview screen says and whether a 3D character is shown.</summary>
    public sealed class PreviewCardContent
    {
        public string Title { get; internal set; }
        public string Message { get; internal set; }
        public bool ShowCharacter { get; internal set; }
    }

    /// <summary>
    /// Turns a recognition outcome into preview copy. Keeping this out of the UI makes the
    /// fallback wording testable, and keeps every "the AI is unavailable" case friendly rather
    /// than an error.
    /// </summary>
    public static class PreviewCopy
    {
        public static PreviewCardContent For(RecognitionOutcome outcome)
        {
            if (outcome == null)
            {
                return Card("Let's try again", "We did not get an answer. Draw something new!", false);
            }

            switch (outcome.Status)
            {
                case RecognitionStatus.Matched:
                    if (outcome.IsFallback)
                    {
                        return Card(
                            "A friend is here",
                            "We were not sure what you drew, so here is a friend you can meet.",
                            outcome.HasCharacter);
                    }

                    return Card("Look what you drew!", "It is a " + Label(outcome) + "!", outcome.HasCharacter);

                case RecognitionStatus.LowConfidence:
                    return Card(
                        "Is this your creature?",
                        "We think it is a " + Label(outcome) + ".",
                        outcome.HasCharacter);

                case RecognitionStatus.InvalidDrawing:
                    return Card("Let's draw it again", outcome.Message, false);

                case RecognitionStatus.RateLimited:
                    return Card("Let's slow down", outcome.Message, outcome.HasCharacter);

                case RecognitionStatus.Unrecognized:
                    return Card("A friend is here instead", outcome.Message, outcome.HasCharacter);

                default:
                    return Card("The drawing helper is resting", outcome.Message, outcome.HasCharacter);
            }
        }

        /// <summary>
        /// A creation the child saved earlier. Reopening is not recognition, so the copy says the
        /// creature is back rather than claiming the drawing was just understood.
        /// </summary>
        public static PreviewCardContent ForSavedCreation(string characterName, bool characterFound)
        {
            string name = string.IsNullOrWhiteSpace(characterName) ? "creature" : characterName.Trim();

            if (characterFound)
            {
                return Card("Your creature is back", "Here is the " + name + " you saved.", true);
            }

            return Card(
                "Your drawing is safe",
                "This friend is not installed any more, but your drawing of the " + name + " is still here.",
                false);
        }

        private static string Label(RecognitionOutcome outcome)
        {
            if (!string.IsNullOrWhiteSpace(outcome.Label))
            {
                return outcome.Label.Trim();
            }

            return "creature";
        }

        private static PreviewCardContent Card(string title, string message, bool showCharacter)
        {
            return new PreviewCardContent
            {
                Title = title,
                Message = message,
                ShowCharacter = showCharacter
            };
        }
    }
}
