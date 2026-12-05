using System;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>The first screen: the app's name and a tap anywhere to continue.</summary>
    public sealed class SplashScreen
    {
        public SplashScreen(RectTransform parent, Action onContinue)
        {
            RectTransform root = AppUi.CreatePanel(parent, "SplashScreen", AppUi.Background);
            Root = root.gameObject;

            // The whole splash is the button, so a child can tap anywhere.
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = root.GetComponent<Image>();
            if (onContinue != null)
            {
                button.onClick.AddListener(delegate { onContinue(); });
            }

            Text title = AppUi.CreateLabel(root, "Shaka Laka", 104, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.04f, 0.52f), new Vector2(0.96f, 0.70f));

            Text subtitle = AppUi.CreateLabel(root, "Bhoom Bhoom!", 60, AppUi.Accent, TextAnchor.MiddleCenter);
            AppUi.Place(subtitle.rectTransform, new Vector2(0.04f, 0.42f), new Vector2(0.96f, 0.52f));

            Text hint = AppUi.CreateLabel(root, "Tap anywhere to start", 34, AppUi.Muted, TextAnchor.MiddleCenter);
            AppUi.Place(hint.rectTransform, new Vector2(0.10f, 0.10f), new Vector2(0.90f, 0.20f));
        }

        public GameObject Root { get; private set; }
    }
}
