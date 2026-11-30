using System.Collections.Generic;
using TMPro;
using static BLMapCheck.BeatmapScanner.Data.Criteria.InfoCrit;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using static UnityEngine.InputSystem.HID.HID;
using Object = UnityEngine.Object;

namespace ChroMapper_LightModding.UI
{
    internal class UIHelper
    {
        // Credit goes to Top_Cat's CM-JS UI for this source code
        // Symbol and color of a criteria status. The shape tells the statuses apart without relying on color (colorblind players).
        // Only use characters the ChroMapper font has, missing ones show up as a square.
        public static (string Symbol, Color Color) CriteriaStatus(CritResult severity) => severity switch
        {
            CritResult.Success => ("●", Color.green),
            CritResult.Warning => ("<b>!</b>", new Color(1f, 0.5f, 0f)), // Orange, yellow is too close to green. The font has no triangle glyph
            CritResult.Fail => ("<b>X</b>", Color.red),
            _ => ("<b>-</b>", Color.gray), // Not checked
        };

        public static void AddButton(Transform parent, string title, string text, Vector2 pos, UnityAction onClick, float width = 60, float height = 25, float fontSize = 12, string tooltip = "")
        {
            var button = Object.Instantiate(PersistentUI.Instance.ButtonPrefab, parent);
            MoveTransform(button.transform, width, height, 0.5f, 1, pos.x, pos.y);
            
            button.name = title;
            button.Button.onClick.AddListener(onClick);

            button.SetText(text);
            button.Text.enableAutoSizing = false;
            button.Text.fontSize = fontSize;
            
            if (!string.IsNullOrWhiteSpace(tooltip))
            {
                var tt = button.gameObject.AddComponent<Tooltip>();
                tt.TooltipOverride = tooltip;
            }
        }

        public static void AddImageButton(Transform parent, string title, Sprite image, Vector2 pos, UnityAction onClick)
        {
            var button = Object.Instantiate(PersistentUI.Instance.ButtonPrefab, parent);
            MoveTransform(button.transform, 23, 23, 0.5f, 1, pos.x, pos.y);

            button.name = title;
            button.Button.onClick.AddListener(onClick);

            button.SetImage(image);
            button.Image.transform.rotation = Quaternion.identity;
        }

        public static TextMeshProUGUI AddLabel(Transform parent, string title, string text, Vector2 pos, Vector2? size = null, TextAlignmentOptions? alignment = null, Color? color = null, float fontSize = 14)
        {
            var entryLabel = new GameObject(title + " Label", typeof(TextMeshProUGUI));
            var rectTransform = ((RectTransform)entryLabel.transform);
            rectTransform.SetParent(parent);

            if (size != null) MoveTransform(rectTransform, size.Value.x, size.Value.y, 0.5f, 1, pos.x, pos.y);
            else MoveTransform(rectTransform, 110, 24, 0.5f, 1, pos.x, pos.y);
            var textComponent = entryLabel.GetComponent<TextMeshProUGUI>();

            textComponent.name = title;
            textComponent.font = PersistentUI.Instance.ButtonPrefab.Text.font;
            if (alignment != null) textComponent.alignment = (TextAlignmentOptions)alignment;
            else textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.fontSize = fontSize;
            textComponent.text = text;
            if (color != null)
            {
                textComponent.color = (Color)color;
            }
            return textComponent;
        }

        public static void AddErrorLabel(Transform parent, string title, string text, Vector2 pos)
        {
            var entryLabel = new GameObject(title + " Label", typeof(TextMeshProUGUI));
            var rectTransform = ((RectTransform)entryLabel.transform);
            rectTransform.SetParent(parent);

            MoveTransform(rectTransform, 110, 24, 0.5f, 1, pos.x, pos.y);
            var textComponent = entryLabel.GetComponent<TextMeshProUGUI>();

            textComponent.name = title;
            textComponent.font = PersistentUI.Instance.ButtonPrefab.Text.font;
            textComponent.alignment = TextAlignmentOptions.Center;
            textComponent.fontSize = 10;
            textComponent.color = Color.red;
            textComponent.text = text;
        }

        public static UITextInput AddTextInput(Transform parent, string title, string text, Vector2 pos, string value, UnityAction<string> onChange, float sizeX = 55, float sizeY = 20)
        {
            var entryLabel = new GameObject(title + " Label", typeof(TextMeshProUGUI));
            var rectTransform = ((RectTransform)entryLabel.transform);
            rectTransform.SetParent(parent);

            MoveTransform(rectTransform, 50, 16, 0.5f, 1, pos.x - 27.5f, pos.y);
            var textComponent = entryLabel.GetComponent<TextMeshProUGUI>();

            textComponent.name = title;
            textComponent.font = PersistentUI.Instance.ButtonPrefab.Text.font;
            textComponent.alignment = TextAlignmentOptions.Right;
            textComponent.fontSize = 12;
            textComponent.text = text;

            var textInput = Object.Instantiate(PersistentUI.Instance.TextInputPrefab, parent);
            MoveTransform(textInput.transform, sizeX, sizeY, 0.5f, 1, pos.x + 27.5f, pos.y);
            textInput.GetComponent<Image>().pixelsPerUnitMultiplier = 3;
            textInput.InputField.text = value;
            textInput.InputField.onFocusSelectAll = false;
            textInput.InputField.textComponent.alignment = TextAlignmentOptions.Left;
            textInput.InputField.textComponent.fontSize = 10;

            textInput.InputField.onValueChanged.AddListener(onChange);
            return textInput;
        }

        // Makes a text input multi-line with a vertical scrollbar on its right edge, for text taller than the box.
        // The mouse wheel also scrolls it once the text overflows.
        public static Scrollbar AddVerticalScrollbar(TMP_InputField inputField, float width = 10)
        {
            inputField.lineType = TMP_InputField.LineType.MultiLineNewline;
            inputField.textComponent.enableWordWrapping = true;

            var scrollbarObject = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            var scrollbarRect = (RectTransform)scrollbarObject.transform;
            scrollbarRect.SetParent(inputField.transform, false);
            scrollbarRect.anchorMin = new Vector2(1, 0);
            scrollbarRect.anchorMax = new Vector2(1, 1);
            scrollbarRect.pivot = new Vector2(1, 0.5f);
            scrollbarRect.sizeDelta = new Vector2(width, 0);
            scrollbarRect.anchoredPosition = Vector2.zero;

            var background = scrollbarObject.GetComponent<Image>();
            background.sprite = PersistentUI.Instance.Sprites.Background;
            background.type = Image.Type.Sliced;
            background.color = new Color(0.2f, 0.2f, 0.2f);

            var slidingArea = new GameObject("Sliding Area", typeof(RectTransform));
            var slidingRect = (RectTransform)slidingArea.transform;
            slidingRect.SetParent(scrollbarRect, false);
            slidingRect.anchorMin = Vector2.zero;
            slidingRect.anchorMax = Vector2.one;
            slidingRect.sizeDelta = Vector2.zero;

            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            var handleRect = (RectTransform)handle.transform;
            handleRect.SetParent(slidingRect, false);
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = Vector2.one;
            handleRect.sizeDelta = Vector2.zero;

            var handleImage = handle.GetComponent<Image>();
            handleImage.sprite = PersistentUI.Instance.Sprites.Background;
            handleImage.type = Image.Type.Sliced;
            handleImage.color = new Color(0.6f, 0.6f, 0.6f);

            var scrollbar = scrollbarObject.GetComponent<Scrollbar>();
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.TopToBottom; // TMP uses 0 for the top of the text

            // Keep the text from going under the scrollbar
            if (inputField.textViewport != null)
            {
                inputField.textViewport.offsetMax -= new Vector2(width, 0);
            }

            inputField.verticalScrollbar = scrollbar;
            return scrollbar;
        }

        public static Toggle AddCheckbox(Transform parent, string title, string text, Vector2 pos, bool value, UnityAction<bool> onClick)
        {
            var entryLabel = new GameObject(title + " Label", typeof(TextMeshProUGUI));
            var rectTransform = ((RectTransform)entryLabel.transform);
            rectTransform.SetParent(parent);
            MoveTransform(rectTransform, 50, 16, 0.475f, 0.995f, pos.x + 10, pos.y + 5);
            var textComponent = entryLabel.GetComponent<TextMeshProUGUI>();

            textComponent.name = title;
            textComponent.font = PersistentUI.Instance.ButtonPrefab.Text.font;
            textComponent.alignment = TextAlignmentOptions.Left;
            textComponent.fontSize = 12;
            textComponent.text = text;

            var original = GameObject.Find("Strobe Generator").GetComponentInChildren<Toggle>(true);
            var toggleObject = Object.Instantiate(original, parent.transform);
            MoveTransform(toggleObject.transform, 100, 25, 0.5f, 1, pos.x, pos.y);

            var toggleComponent = toggleObject.GetComponent<Toggle>();
            var colorBlock = toggleComponent.colors;
            colorBlock.normalColor = Color.white;
            toggleComponent.colors = colorBlock;
            toggleComponent.isOn = value;
            
            toggleComponent.onValueChanged.AddListener(onClick);
            return toggleComponent;
        }

        public static UIDropdown AddDropdown(Transform parent, string title, string text, Vector2 pos, List<string> options, UnityAction<int> action = null)
        {
            var dropdown = Object.Instantiate(PersistentUI.Instance.DropdownPrefab);
            var rectTransform = ((RectTransform)dropdown.transform);
            rectTransform.SetParent(parent);
            MoveTransform(rectTransform, 100, 30, 0.5f, 1, pos.x, pos.y);
            dropdown.name = title;
            dropdown.SetOptions(options);

            if (action != null)
                dropdown.Dropdown.onValueChanged.AddListener(action);

            return dropdown;
        }

        public static RectTransform AttachTransform(GameObject obj, float sizeX, float sizeY, float anchorX, float anchorY, float anchorPosX, float anchorPosY, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            RectTransform rectTransform = obj.AddComponent<RectTransform>();
            rectTransform.localScale = new Vector3(1, 1, 1);
            rectTransform.sizeDelta = new Vector2(sizeX, sizeY);
            rectTransform.pivot = new Vector2(pivotX, pivotY);
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(anchorX, anchorY);
            rectTransform.anchoredPosition = new Vector3(anchorPosX, anchorPosY, 0);

            return rectTransform;
        }

        public static void MoveTransform(Transform transform, float sizeX, float sizeY, float anchorX, float anchorY, float anchorPosX, float anchorPosY, float pivotX = 0.5f, float pivotY = 0.5f)
        {
            if (!(transform is RectTransform rectTransform)) return;

            rectTransform.localScale = new Vector3(1, 1, 1);
            rectTransform.sizeDelta = new Vector2(sizeX, sizeY);
            rectTransform.pivot = new Vector2(pivotX, pivotY);
            rectTransform.anchorMin = rectTransform.anchorMax = new Vector2(anchorX, anchorY);
            rectTransform.anchoredPosition = new Vector3(anchorPosX, anchorPosY, 0);
        }
    }
}
