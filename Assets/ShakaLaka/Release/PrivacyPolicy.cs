using System;
using System.Collections.Generic;
using System.Text;

namespace ShakaLaka.Release
{
    /// <summary>
    /// The privacy policy text. It is generated from the same facts the app actually implements:
    /// drawings go to the helper and Gemini, the camera is used only for AR, creations stay on the
    /// phone, and there are no accounts, ads or analytics. The developer name and contact are
    /// placeholders until a real person or company fills them in, and the release check refuses
    /// to build while they are still placeholders.
    /// </summary>
    public static class PrivacyPolicy
    {
        public const string ContactPlaceholder = "[DEVELOPER CONTACT EMAIL]";
        public const string DeveloperPlaceholder = "[DEVELOPER NAME]";
        public const string PolicyUrlPlaceholder = "[PUBLIC POLICY URL]";
        public const string EffectiveDatePlaceholder = "[EFFECTIVE DATE]";

        /// <summary>Topics a policy for this app must cover. Used by the completeness check.</summary>
        private static readonly string[] RequiredTopics =
        {
            "camera",
            "gemini",
            "drawing",
            "delete",
            "account",
            "ads",
            "analytics",
            "contact",
        };

        public static bool IsPlaceholderContact(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                || value.Trim() == ContactPlaceholder
                || value.Trim().IndexOf("example", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string Build(string contactEmail, string effectiveDate, string policyUrl)
        {
            string contact = IsPlaceholderContact(contactEmail)
                ? ContactPlaceholder
                : contactEmail.Trim();
            string date = string.IsNullOrWhiteSpace(effectiveDate)
                ? EffectiveDatePlaceholder
                : effectiveDate.Trim();
            string url = string.IsNullOrWhiteSpace(policyUrl) ? PolicyUrlPlaceholder : policyUrl.Trim();

            var text = new StringBuilder();
            text.Append("# Privacy policy - Shaka Laka Bhoom Bhoom\n\n");
            text.Append("Effective date: ").Append(date).Append("\n\n");
            text.Append("This policy is published at ").Append(url).Append(".\n\n");
            text.Append("Shaka Laka Bhoom Bhoom is made by ").Append(DeveloperPlaceholder)
                .Append(". Questions about privacy can be sent to ").Append(contact).Append(".\n\n");

            text.Append("## The short version\n\n");
            text.Append("The app has no accounts, no ads and no analytics. Drawings are saved on ")
                .Append("the phone. A drawing leaves the phone only when a child taps Use it, so ")
                .Append("that a drawing helper can recognise it. The camera is used only while a ")
                .Append("creature is being placed in the room.\n\n");

            text.Append("## What the app uses, and why\n\n");
            text.Append("### Drawings\n\n");
            text.Append("Drawings are created and kept in the app's private storage on the phone. ")
                .Append("When the child taps Use it, the drawing is sent over the network to the ")
                .Append("drawing-helper address configured in Settings. The helper passes it to ")
                .Append("Google's Gemini API to identify the creature. The helper keeps the ")
                .Append("drawing only in memory for that request and does not write it to disk. ")
                .Append("The helper records request metadata - a request id, time, outcome, and ")
                .Append("the matched character id - but not the drawing itself. An IP address is ")
                .Append("recorded only when a rate limit is hit, to stop abuse.\n\n");

            text.Append("### Camera and augmented reality\n\n");
            text.Append("The camera is requested only when the child chooses to put a creature in ")
                .Append("the room. Camera frames are processed on the phone by Google ARCore to ")
                .Append("find surfaces; the app does not save photos or videos and does not send ")
                .Append("camera images to the helper. On phones without ARCore the camera is never ")
                .Append("needed for drawing, recognition or saving.\n\n");

            text.Append("### Saved creations and settings\n\n");
            text.Append("Saved creations (the drawing and the chosen friend's name) live in the ")
                .Append("app's private storage. The drawing-helper address, text-size choice and ")
                .Append("motion choice are stored on the phone. Nothing is uploaded except the ")
                .Append("drawing described above.\n\n");

            text.Append("### What the app does not do\n\n");
            text.Append("The app has no user accounts, no advertising, no analytics or crash ")
                .Append("reporting, and it does not collect names, email addresses, location, ")
                .Append("contacts, microphone audio or advertising identifiers. It does not sell ")
                .Append("or share personal information.\n\n");

            text.Append("## Third parties\n\n");
            text.Append("Google's Gemini API (Google LLC) processes the drawing for recognition. ")
                .Append("Google's handling of that data is governed by Google's privacy policy and ")
                .Append("the terms of the API account used by the drawing helper. If the helper is ")
                .Append("hosted by a school, club or other organisation, that organisation operates ")
                .Append("it and is responsible for its logs. The app itself ships no third-party ")
                .Append("analytics or advertising SDKs.\n\n");

            text.Append("## Children's privacy\n\n");
            text.Append("The app is designed for children and their grown-ups. It does not ask for ")
                .Append("a name, email address, age or any other personal information. A grown-up ")
                .Append("sets the helper address; that address is not personal information about ")
                .Append("the child. Because no account exists, there is no profile to access or ")
                .Append("correct. A parent or guardian can delete a drawing inside My creations, ")
                .Append("or remove all app data by uninstalling the app.\n\n");

            text.Append("## Keeping and deleting data\n\n");
            text.Append("Drawings on the phone stay until the child deletes them in My creations ")
                .Append("or uninstalls the app. The helper keeps only short-lived request logs; ")
                .Append("ask the person who operates the helper how long those logs are kept. To ")
                .Append("delete data held by the helper, contact the operator at the address that ")
                .Append("appears in the app's Settings on the device.\n\n");

            text.Append("## Security\n\n");
            text.Append("Drawings are sent over the network to the configured helper. A release ")
                .Append("should use an HTTPS helper address; a plain HTTP address is suitable only ")
                .Append("for a trusted local network during testing. No method of transmission or ")
                .Append("storage is completely secure, but the app keeps the drawing on the phone ")
                .Append("unless the child explicitly asks for recognition.\n\n");

            text.Append("## Changes\n\n");
            text.Append("If this policy changes, the effective date above changes and the new ")
                .Append("version is published at the same address. Material changes will be ")
                .Append("described in the app's store listing.\n\n");

            text.Append("## Contact\n\n");
            text.Append("Questions about this policy: ").Append(contact).Append(".\n");

            return text.ToString();
        }

        /// <summary>Topics the generated policy does not mention, in lower case.</summary>
        public static IReadOnlyList<string> MissingDisclosures(string markdown)
        {
            var missing = new List<string>();
            string text = (markdown ?? string.Empty).ToLowerInvariant();

            for (int i = 0; i < RequiredTopics.Length; i++)
            {
                if (text.IndexOf(RequiredTopics[i], StringComparison.Ordinal) < 0)
                {
                    missing.Add(RequiredTopics[i]);
                }
            }

            return missing;
        }

        public static string ToMarkdown(string contactEmail, string effectiveDate, string policyUrl)
        {
            return Build(contactEmail, effectiveDate, policyUrl);
        }
    }
}
