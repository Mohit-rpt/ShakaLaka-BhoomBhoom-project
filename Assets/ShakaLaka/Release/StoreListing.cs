using System.Collections.Generic;

namespace ShakaLaka.Release
{
    /// <summary>
    /// The store copy, with Google Play's limits enforced in code. The same text is exported to
    /// docs/STORE_LISTING.md so the reviewer, the developer and the app cannot drift apart.
    /// </summary>
    public static class StoreListing
    {
        public const int TitleMaxLength = 30;
        public const int ShortDescriptionMaxLength = 80;
        public const int FullDescriptionMaxLength = 4000;

        public const string Title = "Shaka Laka Bhoom Bhoom";

        public const string ShortDescription =
            "Draw a creature, meet it in your room, and keep every friend you make.";

        public const string FullDescription =
            "Draw with your finger, then meet the creature you made.\n\n" +
            "Shaka Laka Bhoom Bhoom turns a child's drawing into a 3D friend. Sketch a monster, " +
            "a dragon or something nobody has ever seen, tap Use it, and the app works out which " +
            "friend you drew. The creature appears, turns around so you can see it, and can be " +
            "placed on the floor of your own room with augmented reality.\n\n" +
            "WHAT YOU CAN DO\n" +
            "- Draw with a finger, choosing colours and brush sizes, with undo and clear.\n" +
            "- Send the drawing to your drawing helper so it can be recognised.\n" +
            "- Meet the matched 3D creature and watch it move.\n" +
            "- Put the creature in your room with AR, drag it, pinch to resize it, twist to turn " +
            "it, and put it back where it started.\n" +
            "- Save favourites in My creations, open them again later, and delete the ones you no " +
            "longer want.\n" +
            "- Ask a grown-up to change the drawing-helper address, text size or motion in Settings.\n\n" +
            "MADE FOR SMALL HANDS\n" +
            "- Big buttons with generous touch targets.\n" +
            "- A larger-text option and a reduced-motion option.\n" +
            "- Friendly messages instead of error codes when the helper or the internet is " +
            "unavailable.\n\n" +
            "WHAT YOU NEED\n" +
            "- An Android phone with a camera.\n" +
            "- Augmented reality needs a phone that supports ARCore. On other phones you can still " +
            "draw, meet your creature and save it.\n" +
            "- Recognition needs the drawing helper: a small computer on your home network, set up " +
            "by a grown-up. Without it the app still lets you draw and shows a friend you can play " +
            "with.\n\n" +
            "PRIVACY\n" +
            "- No accounts, no ads and no analytics.\n" +
            "- Drawings are saved only on your phone.\n" +
            "- When you tap Use it, the drawing is sent to your drawing helper and then to Google's " +
            "Gemini API so it can be recognised. The helper keeps the drawing only in memory for " +
            "that request.\n" +
            "- The camera is used only while you are placing a creature in your room; no photos or " +
            "videos are saved or sent.\n\n" +
            "Shaka Laka Bhoom Bhoom is made for children and their grown-ups.";

        public static IReadOnlyList<string> Validate()
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(Title))
            {
                problems.Add("The title is empty.");
            }
            else if (Title.Length > TitleMaxLength)
            {
                problems.Add("The title is " + Title.Length + " characters; Google Play allows " +
                    TitleMaxLength + ".");
            }

            if (string.IsNullOrWhiteSpace(ShortDescription))
            {
                problems.Add("The short description is empty.");
            }
            else if (ShortDescription.Length > ShortDescriptionMaxLength)
            {
                problems.Add("The short description is " + ShortDescription.Length +
                    " characters; Google Play allows " + ShortDescriptionMaxLength + ".");
            }

            if (string.IsNullOrWhiteSpace(FullDescription))
            {
                problems.Add("The full description is empty.");
            }
            else if (FullDescription.Length > FullDescriptionMaxLength)
            {
                problems.Add("The full description is " + FullDescription.Length +
                    " characters; Google Play allows " + FullDescriptionMaxLength + ".");
            }

            if (FullDescription.Contains("TODO") || FullDescription.Contains("[") ||
                FullDescription.Contains("]"))
            {
                problems.Add("The full description still contains a placeholder.");
            }

            return problems;
        }

        /// <summary>The listing as a printable page for a reviewer or the Play Console.</summary>
        public static string ToMarkdown()
        {
            return "# Store listing\n\n" +
                "Exported from `ShakaLaka.Release.StoreListing`. Character counts are checked by " +
                "the release validator and the project verify script.\n\n" +
                "## App name (" + Title.Length + "/" + TitleMaxLength + " characters)\n\n" +
                Title + "\n\n" +
                "## Short description (" + ShortDescription.Length + "/" +
                ShortDescriptionMaxLength + " characters)\n\n" +
                ShortDescription + "\n\n" +
                "## Full description (" + FullDescription.Length + "/" +
                FullDescriptionMaxLength + " characters)\n\n" +
                FullDescription + "\n\n" +
                "## Category and declarations\n\n" +
                "- Category: Educational (alternative: Entertainment).\n" +
                "- Ads: none.\n" +
                "- In-app purchases: none.\n" +
                "- Accounts: none.\n" +
                "- Target audience: children and families; complete the Play Families policy and " +
                "content rating honestly.\n" +
                "- Permissions: camera (AR placement only) and internet (drawing helper).\n" +
                "- Privacy policy URL: required; see `docs/RELEASE.md`.\n";
        }
    }
}
