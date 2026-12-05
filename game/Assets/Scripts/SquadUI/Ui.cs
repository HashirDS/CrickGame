// Small uGUI building helpers shared by the squad screen and the results panel.
// Layout uses a 1920 x 1080 landscape reference scaled to the screen height, inside the safe area,
// with a 1920-wide content area centred so wide phones get even margins.
using System;
using Crease.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Crease.SquadUI
{
    public sealed class Ui
    {
        public const float RefH = 1080f;

        public readonly Canvas Canvas;
        public readonly RectTransform Content;
        readonly Font font;

        public Ui(Transform parent, string name, int sortingOrder)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            Canvas = root.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = sortingOrder;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, RefH);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            var safe = Node(root.transform, "Safe area");
            Stretch(safe);
            Rect sa = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
                safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            }
            Content = Node(safe, "Content");
            Content.anchorMin = Content.anchorMax = new Vector2(0.5f, 0.5f);
            Content.pivot = new Vector2(0.5f, 0.5f);
            Content.sizeDelta = new Vector2(1920, RefH);
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem));
            go.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        public Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, Rect r, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align; t.fontStyle = style;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Place(t.rectTransform, r);
            return t;
        }

        /// <summary>A rounded button that fires on touch-down (PressButton), so tests can tap it too.</summary>
        public RectTransform Button(Transform parent, string name, string text, Rect r, Color fill, Color ink, Action onPress)
        {
            var img = Img(parent, name, UiSprites.Rounded, fill, true);
            Place(img.rectTransform, r);
            img.gameObject.AddComponent<PressButton>().OnPress = onPress;
            Label(img.rectTransform, "Label", text, 30, ink, TextAnchor.MiddleCenter, TL(0, 0, r.width, r.height), FontStyle.Bold);
            return img.rectTransform;
        }

        public RectTransform Panel(Transform parent, string name, Rect r, Color color)
        {
            var img = Img(parent, name, UiSprites.Rounded, color, false);
            Place(img.rectTransform, r);
            return img.rectTransform;
        }

        /// <summary>A rect from the top-left corner: x right, y down (negative), width, height.</summary>
        public static Rect TL(float x, float y, float w, float h) { return new Rect(x, y, w, h); }

        public static void Place(RectTransform t, Rect r)
        {
            t.anchorMin = t.anchorMax = new Vector2(0, 1);
            t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(r.x, r.y);
            t.sizeDelta = new Vector2(r.width, r.height);
        }

        public static void Stretch(RectTransform t)
        {
            t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
        }

        public static RectTransform Node(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Color Hex(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }
    }
}
