using System;
using System.Collections.Generic;
using ShakaLaka.Creations;
using UnityEngine;
using UnityEngine.UI;

namespace ShakaLaka.App
{
    /// <summary>One row in the creations list: the saved record plus its picture, if it has one.</summary>
    public sealed class CreationCard
    {
        public CreationCard(CreationRecord record, Sprite thumbnail, Texture2D texture)
        {
            Record = record;
            Thumbnail = thumbnail;
            Texture = texture;
        }

        public CreationRecord Record { get; private set; }

        public Sprite Thumbnail { get; private set; }

        /// <summary>The texture behind <see cref="Thumbnail"/>; the app owns and disposes it.</summary>
        public Texture2D Texture { get; private set; }
    }

    /// <summary>
    /// "My creations": a scrolling list of saved drawings. Each row has the child's picture, the
    /// friend's name, when it was made, and an Open and a Delete button. Delete asks for a second
    /// tap, so a child cannot erase something with one stray finger.
    /// </summary>
    public sealed class CreationListScreen : IDisposable
    {
        private const float ConfirmSeconds = 4f;

        private readonly Action<string> _onOpen;
        private readonly Action<string> _onDelete;
        private readonly RectTransform _content;
        private readonly Text _empty;
        private readonly Text _notice;
        private readonly List<GameObject> _rows = new List<GameObject>();
        private readonly Dictionary<string, Text> _deleteLabels = new Dictionary<string, Text>();

        private string _pendingDelete;
        private float _pendingUntil;

        public CreationListScreen(
            RectTransform parent,
            Action onBack,
            Action onDraw,
            Action<string> onOpen,
            Action<string> onDelete)
        {
            _onOpen = onOpen;
            _onDelete = onDelete;

            RectTransform root = AppUi.CreatePanel(parent, "CreationsScreen", AppUi.Background);
            Root = root.gameObject;

            Text title = AppUi.CreateLabel(root, "My creations", 56, AppUi.TextColor, TextAnchor.MiddleCenter);
            AppUi.Place(title.rectTransform, new Vector2(0.05f, 0.89f), new Vector2(0.95f, 0.97f));

            _notice = AppUi.CreateLabel(root, string.Empty, 28, AppUi.Accent, TextAnchor.MiddleCenter);
            AppUi.Place(_notice.rectTransform, new Vector2(0.06f, 0.82f), new Vector2(0.94f, 0.88f));

            RectTransform viewport = AppUi.CreatePanel(root, "Viewport", new Color(0f, 0f, 0f, 0f));
            AppUi.Place(viewport, new Vector2(0.04f, 0.17f), new Vector2(0.96f, 0.81f));
            viewport.gameObject.AddComponent<RectMask2D>();

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 30f;

            var list = new GameObject("List", typeof(RectTransform));
            list.transform.SetParent(viewport, false);
            _content = list.GetComponent<RectTransform>();
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.anchoredPosition = Vector2.zero;
            _content.sizeDelta = Vector2.zero;

            var layout = list.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.padding = new RectOffset(0, 0, 0, 0);
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = list.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = _content;

            _empty = AppUi.CreateLabel(
                root,
                CreationLabels.EmptyTitle + "\n" + CreationLabels.EmptyHint,
                34,
                AppUi.Muted,
                TextAnchor.MiddleCenter);
            AppUi.Place(_empty.rectTransform, new Vector2(0.08f, 0.42f), new Vector2(0.92f, 0.58f));

            Button back = AppUi.CreateButton(root, "Back", AppUi.Surface, AppUi.TextColor, 36, onBack);
            AppUi.Place(back.GetComponent<RectTransform>(), new Vector2(0.06f, 0.04f), new Vector2(0.46f, 0.13f));

            Button draw = AppUi.CreateButton(root, "Draw another", AppUi.Accent, AppUi.TextColor, 36, onDraw);
            AppUi.Place(draw.GetComponent<RectTransform>(), new Vector2(0.54f, 0.04f), new Vector2(0.94f, 0.13f));
        }

        public GameObject Root { get; private set; }

        /// <summary>Rebuilds the list. The screen does not dispose the pictures; the app does.</summary>
        public void SetItems(IReadOnlyList<CreationCard> cards)
        {
            ClearRows();

            if (cards == null || cards.Count == 0)
            {
                _empty.gameObject.SetActive(true);
                SetNotice(string.Empty);
                return;
            }

            _empty.gameObject.SetActive(false);

            for (int i = 0; i < cards.Count; i++)
            {
                _rows.Add(BuildRow(cards[i]));
            }
        }

        public void SetNotice(string message)
        {
            if (_notice != null)
            {
                _notice.text = string.IsNullOrEmpty(message) ? string.Empty : message;
            }
        }

        /// <summary>
        /// Called from the app's update loop. Puts a delete button back to "Delete" when the child
        /// changes their mind, instead of leaving "Tap again" on screen forever.
        /// </summary>
        public void Tick(float unscaledNow)
        {
            if (_pendingDelete == null || unscaledNow < _pendingUntil)
            {
                return;
            }

            string id = _pendingDelete;
            _pendingDelete = null;
            _pendingUntil = 0f;
            SetDeleteLabel(id, "Delete");
            SetNotice(string.Empty);
        }

        public void Dispose()
        {
            ClearRows();
        }

        private GameObject BuildRow(CreationCard card)
        {
            var row = new GameObject(
                "Creation",
                typeof(RectTransform),
                typeof(Image),
                typeof(LayoutElement));
            row.transform.SetParent(_content, false);

            var background = row.GetComponent<Image>();
            background.color = AppUi.Card;

            var element = row.GetComponent<LayoutElement>();
            element.preferredHeight = 240f;
            element.minHeight = 240f;

            RectTransform frame = AppUi.CreatePanel(row.transform, "Thumbnail", Color.white);
            AppUi.Place(frame, new Vector2(0.03f, 0.08f), new Vector2(0.30f, 0.92f));

            if (card.Thumbnail != null)
            {
                var picture = new GameObject("Drawing", typeof(RectTransform), typeof(Image));
                picture.transform.SetParent(frame, false);

                var pictureRect = picture.GetComponent<RectTransform>();
                pictureRect.anchorMin = Vector2.zero;
                pictureRect.anchorMax = Vector2.one;
                pictureRect.offsetMin = new Vector2(8f, 8f);
                pictureRect.offsetMax = new Vector2(-8f, -8f);

                var image = picture.GetComponent<Image>();
                image.sprite = card.Thumbnail;
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            else
            {
                Text missing = AppUi.CreateLabel(frame, "?", 64, AppUi.Muted, TextAnchor.MiddleCenter);
                AppUi.Place(missing.rectTransform, new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));
            }

            Text name = AppUi.CreateLabel(
                row.transform,
                card.Record.DisplayName,
                34,
                AppUi.TextColor,
                TextAnchor.MiddleLeft);
            AppUi.Place(name.rectTransform, new Vector2(0.33f, 0.52f), new Vector2(0.68f, 0.95f));

            Text date = AppUi.CreateLabel(
                row.transform,
                CreationLabels.DescribeDate(card.Record.CreatedUtc, DateTime.Now),
                26,
                AppUi.Muted,
                TextAnchor.MiddleLeft);
            AppUi.Place(date.rectTransform, new Vector2(0.33f, 0.06f), new Vector2(0.68f, 0.44f));

            Button open = AppUi.CreateButton(
                row.transform,
                "Open",
                AppUi.Accent,
                AppUi.TextColor,
                30,
                delegate { _onOpen(card.Record.id); });
            AppUi.Place(open.GetComponent<RectTransform>(), new Vector2(0.71f, 0.52f), new Vector2(0.97f, 0.92f));

            Button delete = AppUi.CreateButton(
                row.transform,
                "Delete",
                AppUi.Surface,
                AppUi.TextColor,
                30,
                delegate { HandleDeleteClick(card.Record.id); });
            AppUi.Place(delete.GetComponent<RectTransform>(), new Vector2(0.71f, 0.08f), new Vector2(0.97f, 0.48f));

            _deleteLabels[card.Record.id] = delete.GetComponentInChildren<Text>();
            return row;
        }

        private void HandleDeleteClick(string id)
        {
            if (_pendingDelete == id)
            {
                _pendingDelete = null;
                _pendingUntil = 0f;
                SetNotice(string.Empty);
                _onDelete(id);
                return;
            }

            ResetPendingDelete();

            _pendingDelete = id;
            _pendingUntil = Time.unscaledTime + ConfirmSeconds;
            SetDeleteLabel(id, "Tap again");
            SetNotice("Tap again to delete this one.");
        }

        private void ResetPendingDelete()
        {
            if (_pendingDelete == null)
            {
                return;
            }

            SetDeleteLabel(_pendingDelete, "Delete");
            _pendingDelete = null;
            _pendingUntil = 0f;
        }

        private void SetDeleteLabel(string id, string text)
        {
            Text label;
            if (_deleteLabels.TryGetValue(id, out label) && label != null)
            {
                label.text = text;
            }
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                AppUi.DestroyObject(_rows[i]);
            }

            _rows.Clear();
            _deleteLabels.Clear();
            ResetPendingDelete();
            _pendingDelete = null;
        }
    }
}
