using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NoodleRush
{
    public static class UIFactory
    {
        public static readonly Color PanelColor = new Color(0.10f, 0.08f, 0.12f, 0.95f);
        public static readonly Color ButtonColor = new Color(0.80f, 0.22f, 0.18f, 1f);
        public static readonly Color AccentColor = new Color(1f, 0.80f, 0.25f, 1f);

        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        public static void Size(Component c, float width, float height)
        {
            ((RectTransform)c.transform).sizeDelta = new Vector2(width, height);
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = width;
            le.minHeight = le.preferredHeight = height;
        }

        public static Image CreateImage(string name, Transform parent, Color color)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string text, float fontSize,
            TextAlignmentOptions align = TextAlignmentOptions.Center, Color? color = null)
        {
            var rt = CreateRect("Text", parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.text = text;
            t.fontSize = fontSize;
            t.alignment = align;
            t.color = color ?? Color.white;
            t.raycastTarget = false;
            return t;
        }

        public static RectTransform CreateScreen(Transform parent, string name, Color dim)
        {
            var img = CreateImage(name, parent, dim);
            Stretch(img.rectTransform);
            return img.rectTransform;
        }

        public static RectTransform CreateColumn(Transform parent, string name, Vector2 size, float spacing)
        {
            var img = CreateImage(name, parent, PanelColor);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;

            var v = img.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childAlignment = TextAnchor.MiddleCenter;
            v.spacing = spacing;
            v.padding = new RectOffset(30, 30, 30, 30);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            return rt;
        }

        public static RectTransform CreateRow(Transform parent, float width, float height, float spacing)
        {
            var rt = CreateRect("Row", parent);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.childAlignment = TextAnchor.MiddleCenter;
            h.spacing = spacing;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            Size(rt, width, height);
            return rt;
        }

        public static Button CreateButton(Transform parent, string label, Vector2 size, UnityAction onClick)
        {
            var img = CreateImage(label + "Button", parent, ButtonColor);
            Size(img, size.x, size.y);

            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.85f, 0.85f, 1f);
            colors.pressedColor = new Color(0.65f, 0.65f, 0.65f, 1f);
            button.colors = colors;

            var text = CreateText(img.transform, label, 34f);
            Stretch(text.rectTransform);

            button.onClick.AddListener(onClick);
            return button;
        }

        public static void SetLabel(Button button, string label)
        {
            var text = button.GetComponentInChildren<TMP_Text>();
            if (text != null) text.text = label;
        }

        public static Slider CreateSlider(Transform parent, string label, float value, UnityAction<float> onChanged)
        {
            var row = CreateRect(label + "Row", parent);
            Size(row, 1000f, 60f);

            var text = CreateText(row, label, 32f, TextAlignmentOptions.MidlineLeft);
            text.rectTransform.anchorMin = new Vector2(0f, 0f);
            text.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;

            var sliderRect = CreateRect("Slider", row);
            sliderRect.anchorMin = new Vector2(0.45f, 0.25f);
            sliderRect.anchorMax = new Vector2(1f, 0.75f);
            sliderRect.offsetMin = Vector2.zero;
            sliderRect.offsetMax = Vector2.zero;

            var background = CreateImage("Background", sliderRect, new Color(0.25f, 0.25f, 0.3f, 1f));
            Stretch(background.rectTransform);

            var fillArea = CreateRect("Fill Area", sliderRect);
            Stretch(fillArea);
            var fill = CreateImage("Fill", fillArea, AccentColor);
            Stretch(fill.rectTransform);

            var handleArea = CreateRect("Handle Slide Area", sliderRect);
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(15f, 0f);
            handleArea.offsetMax = new Vector2(-15f, 0f);
            var handle = CreateImage("Handle", handleArea, Color.white);
            handle.rectTransform.sizeDelta = new Vector2(30f, 0f);

            var slider = sliderRect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(onChanged);
            return slider;
        }
    }
}
