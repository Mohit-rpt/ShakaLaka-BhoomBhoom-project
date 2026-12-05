using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// The child's starting point. It reports honestly whether characters are installed, so the
    /// empty-catalog state is visible before drawing rather than after, and it is the way back to
    /// everything the child has already made.
    /// </summary>
    public sealed class HomeScreen
    {
        public HomeScreen(
            RectTransform parent,
            int characterCount,
            Action onStartDrawing,
            Action onOpenCreations,
            Action onOpenSettings,
            string helperNotice)
        {
            RectTransform root = AppUi.CreatePanel(parent, "HomeScreen", AppUi.Background);
            Root = root.gameObject;

            Text title = AppUi.CreateLabel(root, "Shaka Laka", 82, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.88f));

            // A grown-up's door, kept small and out of the way of the big play buttons.
            Button settings = AppUi.CreateButton(
                root,
                "Settings",
                AppUi.Surface,
                AppUi.Muted,
                26,
                onOpenSettings);
            AppUi.Place(settings.GetComponent<RectTransform>(), new Vector2(0.04f, 0.895f), new Vector2(0.26f, 0.955f));

            Text subtitle = AppUi.CreateLabel(
                root,
                "Draw a creature.\nThen meet it in real life.",
                38,
                AppUi.Muted,
                TextAnchor.MiddleCenter);
            AppUi.Place(subtitle.rectTransform, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.74f));

            Button start = AppUi.CreateButton(root, "Start drawing", AppUi.Accent, AppUi.TextColor, 46, onStartDrawing);
            AppUi.Place(start.GetComponent<RectTransform>(), new Vector2(0.15f, 0.44f), new Vector2(0.85f, 0.55f));

            Button creations = AppUi.CreateButton(
                root,
                "My creations",
                AppUi.Surface,
                AppUi.TextColor,
                40,
                onOpenCreations);
            AppUi.Place(creations.GetComponent<RectTransform>(), new Vector2(0.15f, 0.33f), new Vector2(0.85f, 0.42f));

            // Only set when two requests in a row could not reach the helper, so Home can warn
            // before a drawing is made rather than after a wait.
            Text helper = AppUi.CreateLabel(
                root,
                string.IsNullOrEmpty(helperNotice) ? string.Empty : helperNotice,
                26,
                AppUi.Accent,
                TextAnchor.MiddleCenter);
            AppUi.Place(helper.rectTransform, new Vector2(0.08f, 0.24f), new Vector2(0.92f, 0.325f));

            string friends;
            if (characterCount <= 0)
            {
                friends = "No friends are installed yet.\nAsk a grown-up to add one.";
            }
            else if (characterCount == 1)
            {
                friends = "1 friend is ready to play.";
            }
            else
            {
                friends = characterCount + " friends are ready to play.";
            }

            Text status = AppUi.CreateLabel(root, friends, 30, characterCount > 0 ? AppUi.Muted : AppUi.Accent, TextAnchor.MiddleCenter);
            AppUi.Place(status.rectTransform, new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.235f));

            Text steps = AppUi.CreateLabel(
                root,
                "1. Draw with your finger\n2. Tap \"Use it\"\n3. Meet your creature",
                30,
                AppUi.Muted,
                TextAnchor.MiddleCenter);
            AppUi.Place(steps.rectTransform, new Vector2(0.10f, 0.04f), new Vector2(0.90f, 0.15f));
        }

        public GameObject Root { get; private set; }
    }
}
