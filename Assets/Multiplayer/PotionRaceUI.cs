#if POTIONLAB_FUSION
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PotionLab.Multiplayer
{
    // A separate overlay matches the lab's warm parchment and dark wood palette.
    // The full-screen modal catches clicks before the existing world click handler.
    public sealed class PotionRaceUI
    {
        static readonly Color Dark = new Color32(45, 29, 39, 255);
        static readonly Color Panel = new Color32(66, 43, 50, 255);
        static readonly Color Gold = new Color32(240, 202, 126, 255);
        static readonly Color Cream = new Color32(250, 238, 212, 255);
        static readonly Color Red = new Color32(125, 56, 59, 255);

        readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly RectTransform canvas, modal, card, hud;
        readonly Button launch, join, dismiss;
        readonly Text title, description, dismissLabel, score;
        readonly InputField room;
        readonly Action<string> connect;

        public bool ModalOpen => modal.gameObject.activeSelf;

        public PotionRaceUI(Transform parent, Action open, Action<string> connect, Action leave)
        {
            this.connect = connect;
            canvas = Rect("Race UI", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Canvas c = canvas.gameObject.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 100;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            launch = MakeButton("Multiplayer", canvas, new Vector2(1, 1), new Vector2(-122, -33),
                new Vector2(224, 46), "MULTIPLAYER", open);

            hud = Rect("Race HUD", canvas, Vector2.one, Vector2.one, new Vector2(-237, -34), new Vector2(454, 55));
            ImageOf(hud, Dark, true);
            score = MakeText("Score", hud, new Vector2(-56, 0), new Vector2(326, 51), 21, "", Gold);
            MakeButton("Leave match", hud, new Vector2(0.5f, 0.5f), new Vector2(163, 0),
                new Vector2(111, 39), "LEAVE", leave);
            hud.gameObject.SetActive(false);

            modal = Rect("Race modal", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ImageOf(modal, new Color(0.06f, 0.03f, 0.08f, 0.84f), true);
            card = Rect("Dialog", modal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(590, 360));
            ImageOf(card, Panel, true);
            title = MakeText("Title", card, new Vector2(0, 119), new Vector2(540, 55), 34, "", Gold);
            description = MakeText("Description", card, new Vector2(0, 36), new Vector2(520, 103), 22, "", Cream);

            var inputRect = Rect("Room code", card, Center, Center, new Vector2(0, -43), new Vector2(400, 52));
            Image background = ImageOf(inputRect, Cream, true);
            room = inputRect.gameObject.AddComponent<InputField>();
            room.targetGraphic = background;
            room.characterLimit = 12;
            room.lineType = InputField.LineType.SingleLine;
            Text inputText = MakeText("Input", inputRect, Vector2.zero, new Vector2(380, 46), 23, "", Dark);
            inputText.alignment = TextAnchor.MiddleCenter;
            room.textComponent = inputText;
            Text hint = MakeText("Placeholder", inputRect, Vector2.zero, new Vector2(380, 46), 21, "Room code (e.g. ALCHEMY)", Dark);
            hint.color = new Color(0.28f, 0.21f, 0.20f, 0.75f);
            room.placeholder = hint;

            join = MakeButton("Join", card, Center, new Vector2(-118, -116), new Vector2(218, 54),
                "CREATE / JOIN", () => this.connect(room.text));
            dismiss = MakeButton("Return", card, Center, new Vector2(118, -116), new Vector2(218, 54),
                "CANCEL", leave);
            dismissLabel = dismiss.GetComponentInChildren<Text>();
            modal.gameObject.SetActive(false);
            launch.gameObject.SetActive(false);
        }

        static Vector2 Center => new Vector2(0.5f, 0.5f);

        public void SetLaunchVisible(bool visible)
        {
            if (launch.gameObject.activeSelf != visible) launch.gameObject.SetActive(visible);
        }

        public void ShowLobby(string message)
        {
            OpenModal();
            title.text = "Potion Race";
            description.text = message;
            room.gameObject.SetActive(true);
            join.gameObject.SetActive(true);
            dismiss.gameObject.SetActive(true);
            dismissLabel.text = "CANCEL";
            dismiss.GetComponent<RectTransform>().anchoredPosition = new Vector2(118, -116);
        }

        public void ShowMessage(string heading, string message, bool canLeave, string button = "LEAVE ROOM")
        {
            OpenModal();
            title.text = heading;
            description.text = message;
            room.gameObject.SetActive(false);
            join.gameObject.SetActive(false);
            dismiss.gameObject.SetActive(canLeave);
            dismissLabel.text = button.ToUpperInvariant();
            dismiss.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -116);
        }

        void OpenModal()
        {
            if (!ModalOpen)
            {
                // Prevent keyboard/controller submit from activating a hidden solo UI button.
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                modal.gameObject.SetActive(true);
            }
            launch.gameObject.SetActive(false);
            hud.gameObject.SetActive(false);
        }

        public void ShowRace(int mine, int theirs)
        {
            if (ModalOpen)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                modal.gameObject.SetActive(false);
            }
            hud.gameObject.SetActive(true);
            score.text = $"YOU  {mine}/2   |   OPPONENT  {theirs}/2";
        }

        public void HideModal()
        {
            modal.gameObject.SetActive(false);
            hud.gameObject.SetActive(false);
        }

        static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = min;
            r.anchorMax = max;
            r.pivot = Center;
            r.anchoredPosition = position;
            r.sizeDelta = size;
            return r;
        }

        static Image ImageOf(RectTransform rect, Color color, bool blocks)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = blocks;
            return image;
        }

        Text MakeText(string name, Transform parent, Vector2 pos, Vector2 size, int fontSize, string value, Color color)
        {
            var label = Rect(name, parent, Center, Center, pos, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = fontSize;
            label.color = color;
            label.text = value;
            label.alignment = TextAnchor.MiddleCenter;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = fontSize;
            label.raycastTarget = false;
            return label;
        }

        Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string label, Action action)
        {
            var rect = Rect(name, parent, anchor, anchor, pos, size);
            Image image = ImageOf(rect, Red, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            MakeText("Label", rect, Vector2.zero, size - new Vector2(12, 8), 20, label, Gold);
            button.onClick.AddListener(() => action());
            return button;
        }
    }
}
#endif
