using System;
using ShakaLaka.Device;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>
    /// Shown over the placement screen before AR starts: why the camera is needed, a button that
    /// asks for it, and a polite way out. If it was refused, the same screen explains how a
    /// grown-up can allow it in Settings. It never forces the child to decide alone.
    /// </summary>
    public sealed class CameraPermissionScreen : IDisposable
    {
        private readonly Text _message;
        private readonly Button _allow;
        private readonly Text _allowLabel;

        public CameraPermissionScreen(
            RectTransform parent,
            CameraPermissionState state,
            Action onAllow,
            Action onNotNow)
        {
            RectTransform root = AppUi.CreatePanel(parent, "CameraPermissionScreen", AppUi.Background);
            Root = root.gameObject;

            Text title = AppUi.CreateLabel(root, "Camera time", 60, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.06f, 0.68f), new Vector2(0.94f, 0.77f));

            _message = AppUi.CreateLabel(
                root,
                CameraPermissionText.For(state),
                34,
                AppUi.TextColor,
                TextAnchor.MiddleCenter);
            AppUi.Place(_message.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.65f));

            _allow = AppUi.CreateButton(
                root,
                CameraPermissionText.ActionLabel(state),
                AppUi.Accent,
                AppUi.TextColor,
                38,
                onAllow);
            AppUi.Place(_allow.GetComponent<RectTransform>(), new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.37f));
            _allowLabel = _allow.GetComponentInChildren<Text>();
            _allow.interactable = state != CameraPermissionState.Requesting;

            Button notNow = AppUi.CreateButton(root, "Not now", AppUi.Surface, AppUi.TextColor, 36, onNotNow);
            AppUi.Place(notNow.GetComponent<RectTransform>(), new Vector2(0.10f, 0.17f), new Vector2(0.90f, 0.25f));
        }

        public GameObject Root { get; private set; }

        public void SetState(CameraPermissionState state)
        {
            if (_message != null)
            {
                _message.text = CameraPermissionText.For(state);
            }

            if (_allowLabel != null)
            {
                _allowLabel.text = CameraPermissionText.ActionLabel(state);
            }

            if (_allow != null)
            {
                _allow.interactable = state != CameraPermissionState.Requesting;
            }
        }

        public void Dispose()
        {
        }
    }
}
