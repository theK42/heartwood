using Heartwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heartwood.Cheats
{
    // The default cheat menu and picker. A game restyles them with prefabs that carry a View with
    // the same references (Heartwood > Create Cheat Menu Override saves these as a start).
    internal static class CheatUI
    {
        public const string MenuAddress = "CheatMenu.prefab";
        public const string PickerAddress = "CheatPicker.prefab";

        private static readonly Color Background = new(0.07f, 0.08f, 0.11f, 1f);
        private static readonly Color Chrome = new(0.20f, 0.22f, 0.28f);

        private const float HeaderHeight = 140f;
        private const float ButtonSize = 120f;

        public static GameObject BuildMenu(Transform parent)
        {
            var view = BuildFrame("CheatMenu", parent, out var safe, out var header);

            var search = HeaderButton(view, header, "Search", null, 0f, 10f);
            var icon = Child(search.transform, "Icon", typeof(MagnifierGraphic));
            Stretch((RectTransform)icon.transform, 24f);
            icon.GetComponent<MagnifierGraphic>().raycastTarget = false;

            var field = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            field.name = "SearchField";
            field.transform.SetParent(header, false);
            var fieldRect = (RectTransform)field.transform;
            fieldRect.anchorMin = Vector2.zero;
            fieldRect.anchorMax = Vector2.one;
            fieldRect.offsetMin = new Vector2(150f, 20f);
            fieldRect.offsetMax = new Vector2(-280f, -20f);
            var input = field.GetComponent<TMP_InputField>();
            input.pointSize = 48f;
            ((TMP_Text)input.placeholder).text = "Search";
            field.SetActive(false);
            view.SetReference("SearchField", field);

            var content = BuildScroll(view, safe, "Scroll");
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(420f, 150f);
            grid.spacing = new Vector2(24f, 24f);
            grid.padding = new RectOffset(24, 24, 24, 24);
            grid.childAlignment = TextAnchor.UpperCenter;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            view.SetReference("Grid", content.gameObject);

            var info = Text(safe, "Info", "", 30f);
            info.color = new Color(0.75f, 0.78f, 0.85f);
            info.margin = new Vector4(24f, 8f, 24f, 8f);
            view.SetReference("Info", info.gameObject);

            var template = Button(view.transform, "ButtonTemplate", "", 44f);
            template.SetActive(false);
            view.SetReference("ButtonTemplate", template);
            return view.gameObject;
        }

        public static GameObject BuildPicker(Transform parent)
        {
            var view = BuildFrame("CheatPicker", parent, out var safe, out _);

            var content = BuildScroll(view, safe, "Scroll");
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 16f;
            layout.padding = new RectOffset(48, 48, 24, 24);
            layout.childControlHeight = false;
            layout.childForceExpandHeight = false;

            var row = Button(view.transform, "RowTemplate", "", 44f);
            row.GetComponent<Image>().color = CheatMenu.ActionColor;
            ((RectTransform)row.transform).sizeDelta = new Vector2(600f, 110f);
            row.SetActive(false);
            view.SetReference("RowTemplate", row);
            return view.gameObject;
        }

        // A full-screen blocker with a header: title, back and close.
        private static View BuildFrame(string name, Transform parent, out RectTransform safe,
            out RectTransform header)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(View));
            root.transform.SetParent(parent, false);
            Stretch((RectTransform)root.transform, 0f);
            root.GetComponent<Image>().color = Background;
            var view = root.GetComponent<View>();

            safe = (RectTransform)Child(root.transform, "Safe", typeof(VerticalLayoutGroup)).transform;
            Stretch(safe, 0f);
            view.SetReference("Safe", safe.gameObject);
            var layout = safe.GetComponent<VerticalLayoutGroup>();
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            header = (RectTransform)Child(safe, "Header", typeof(LayoutElement)).transform;
            var size = header.GetComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = HeaderHeight;

            var title = Text(header, "Title", "Cheats", 56f);
            Stretch(title.rectTransform, 0f);
            title.margin = new Vector4(150f, 0f, 280f, 0f);
            view.SetReference("Title", title.gameObject);

            HeaderButton(view, header, "Back", "<", 1f, -(ButtonSize + 20f));
            HeaderButton(view, header, "Close", "X", 1f, -10f);
            return view;
        }

        private static GameObject HeaderButton(View view, RectTransform header, string name, string label,
            float side, float x)
        {
            var go = Button(header, name, label, 60f);
            go.GetComponent<Image>().color = Chrome;
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(side, 0.5f);
            rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);
            rect.anchoredPosition = new Vector2(x, 0f);
            view.SetReference(name, go);
            return go;
        }

        private static RectTransform BuildScroll(View view, RectTransform parent, string name)
        {
            var scroll = Child(parent, name, typeof(Image), typeof(RectMask2D), typeof(ScrollRect),
                typeof(LayoutElement));
            scroll.GetComponent<Image>().color = Color.clear; // catches drags between buttons
            scroll.GetComponent<LayoutElement>().flexibleHeight = 1f;
            view.SetReference(name, scroll);

            var content = (RectTransform)Child(scroll.transform, "Content").transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = Vector2.zero;

            var rect = scroll.GetComponent<ScrollRect>();
            rect.content = content;
            rect.viewport = (RectTransform)scroll.transform;
            rect.horizontal = false;
            rect.movementType = ScrollRect.MovementType.Clamped;
            rect.scrollSensitivity = 30f;
            return content;
        }

        // A button that is also a View, with references "Button" (itself) and "Label".
        private static GameObject Button(Transform parent, string name, string label, float fontSize)
        {
            var go = Child(parent, name, typeof(Image), typeof(Button), typeof(View));
            var view = go.GetComponent<View>();
            view.SetReference("Button", go);
            if (label != null)
            {
                var text = Text(go.transform, "Label", label, fontSize);
                Stretch(text.rectTransform, 8f);
                text.enableAutoSizing = true;
                text.fontSizeMin = 20f;
                text.fontSizeMax = fontSize;
                view.SetReference("Label", text.gameObject);
            }
            return go;
        }

        private static TextMeshProUGUI Text(Transform parent, string name, string value, float size)
        {
            var text = Child(parent, name, typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        private static GameObject Child(Transform parent, string name, params System.Type[] components)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            foreach (var type in components) go.AddComponent(type);
            return go;
        }

        private static void Stretch(RectTransform rect, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
