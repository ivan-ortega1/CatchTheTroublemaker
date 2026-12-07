using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace CatchTheTroublemaker
{
    /// <summary>Small uGUI factory used to build the whole interface at runtime.</summary>
    public static class CttUi
    {
        private static Font cachedFont;
        private static bool fontSearched;

        public static Color Background => CTTConfig.Parse("#2b1b5a");
        public static Color Panel => CTTConfig.Parse("#3a2a72");
        public static Color Accent => CTTConfig.Parse("#ffd84a");
        public static Color Accent2 => CTTConfig.Parse("#63e6c8");
        public static Color Muted => CTTConfig.Parse("#e8dcff");
        public static Color Danger => CTTConfig.Parse("#ff5f87");
        public static Color Ink => CTTConfig.Parse("#1a1230");

        /// <summary>Uses the project font assigned by UIManager before any label is built.</summary>
        public static void SetFont(Font font)
        {
            if (font == null) return;
            cachedFont = font;
            fontSearched = true;
        }

        public static Font Font
        {
            get
            {
                if (cachedFont != null) return cachedFont;
                if (fontSearched) return null;
                fontSearched = true;

                // Hand-built scenes may not carry the serialized font reference.
                foreach (string path in new[] { "Fonts/DK_Black_Bamboo", "DK_Black_Bamboo" })
                {
                    var resource = Resources.Load<Font>(path);
                    if (resource != null) { cachedFont = resource; return resource; }
                }

                foreach (string name in new[] { "LegacyRuntime.ttf", "Inter-Regular.ttf", "Arial.ttf" })
                {
                    try
                    {
                        var font = Resources.GetBuiltinResource<Font>(name);
                        if (font != null) { cachedFont = font; return font; }
                    }
                    catch { /* try the next built-in name */ }
                }
                return null;
            }
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform PanelAt(string name, Transform parent, Color color)
        {
            var rt = Rect(name, parent);
            Stretch(rt);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.05f, 0.12f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);
            return rt;
        }

        public static void Stretch(RectTransform rt, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 position)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(name, parent);
            Stretch(rt);
            var label = rt.gameObject.AddComponent<Text>();
            if (Font != null) label.font = Font;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = true;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        public static Text LabelAt(Transform parent, string name, string text, int size, Color color,
            Vector2 anchor, Vector2 dimensions, Vector2 position, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var label = Label(parent, name, text, size, color, align);
            Place(label.rectTransform, anchor, dimensions, position);
            return label;
        }

        public static Button Button(Transform parent, string name, string text, Color color, Action onClick,
            Vector2 anchor, Vector2 size, Vector2 position, int fontSize = 30)
        {
            var rt = Rect(name, parent);
            Place(rt, anchor, size, position);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            var button = rt.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.55f, 0.85f);
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            // Shared UI feedback for every button built by the UI factory.
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => { if (button.interactable) CttSfx.Instance?.PlayHover(); });
            var trigger = rt.gameObject.AddComponent<EventTrigger>();
            trigger.triggers.Add(enter);

            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.1f, 0.07f, 0.16f, 0.95f);
            outline.effectDistance = new Vector2(3f, -3f);
            var shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.22f);
            shadow.effectDistance = new Vector2(4f, -4f);
            CttUiMotion.Attach(rt.gameObject);

            button.onClick.AddListener(() => CttSfx.Instance?.PlayPress());
            if (onClick != null) button.onClick.AddListener(() => onClick());
            var caption = Label(rt, "Caption", text, fontSize, Color.white);
            var capOutline = caption.gameObject.AddComponent<Outline>();
            capOutline.effectColor = new Color(0.12f, 0.08f, 0.18f, 0.85f);
            capOutline.effectDistance = new Vector2(1f, -1f);
            return button;
        }

        public static InputField Field(Transform parent, string name, string placeholder, string value,
            Vector2 anchor, Vector2 size, Vector2 position)
        {
            var rt = Rect(name, parent);
            Place(rt, anchor, size, position);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = CTTConfig.Parse("#1a1229");
            var field = rt.gameObject.AddComponent<InputField>();
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = Accent;
            field.selectionColor = new Color(0.3f, 0.5f, 1f, 0.5f);

            var text = Label(rt, "Text", value, 28, Color.white, TextAnchor.MiddleLeft);
            Stretch(text.rectTransform, 16, 16, 6, 6);
            var hint = Label(rt, "Placeholder", placeholder, 26, Muted, TextAnchor.MiddleLeft);
            Stretch(hint.rectTransform, 16, 16, 6, 6);

            field.textComponent = text;
            field.placeholder = hint;
            field.text = value;
            return field;
        }

        /// <summary>Flat coloured square used everywhere as a character icon.</summary>
        public static Image Icon(Transform parent, string name, Color color, Vector2 size,
            Vector2 anchor, Vector2 position)
        {
            var rt = Rect(name, parent);
            Place(rt, anchor, size, position);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// Sprite-backed image. When the sprite is missing, <paramref name="fallback"/>
        /// draws the legacy flat square instead of leaving an empty card.
        /// </summary>
        public static Image SpriteImage(Transform parent, string name, Sprite sprite,
            Vector2 size, Vector2 anchor, Vector2 position, Color? fallback = null)
        {
            var rt = Rect(name, parent);
            Place(rt, anchor, size, position);
            var image = rt.gameObject.AddComponent<Image>();
            SetSprite(image, sprite, fallback ?? Color.clear);
            return image;
        }

        /// <summary>Swaps a character image while keeping the colour fallback in sync.</summary>
        public static void SetSprite(Image image, Sprite sprite, Color fallback, float brightness = 1f)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            Color color = sprite != null ? Color.white : fallback;
            image.color = new Color(color.r * brightness, color.g * brightness,
                color.b * brightness, color.a);
        }

        /// <summary>Coloured square with a light frame, used to mark the local player.</summary>
        public static Image FramedIcon(Transform parent, string name, Color color, Vector2 size,
            Vector2 anchor, Vector2 position, float frame = 4f)
        {
            Icon(parent, name + "Frame", Color.white,
                new Vector2(size.x + frame * 2f, size.y + frame * 2f), anchor, position);
            return Icon(parent, name, color, size, anchor, position);
        }

        /// <summary>Push a button caption aside so a square icon can sit on its left.</summary>
        public static void InsetCaption(Button button, float left)
        {
            var caption = button.GetComponentInChildren<Text>();
            if (caption == null) return;
            caption.rectTransform.anchorMin = Vector2.zero;
            caption.rectTransform.anchorMax = Vector2.one;
            caption.rectTransform.offsetMin = new Vector2(left, 0f);
            caption.rectTransform.offsetMax = new Vector2(-8f, 0f);
            caption.alignment = TextAnchor.MiddleLeft;
        }

        public static RawImage BoardImage(Transform parent)
        {
            var rt = Rect("Board", parent);
            Stretch(rt);
            var image = rt.gameObject.AddComponent<RawImage>();
            image.color = Color.white;
            return image;
        }
    }
}
