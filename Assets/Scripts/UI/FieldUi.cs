using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WastelandDefense.UI
{
    internal static class FieldUi
    {
        public static readonly Color Coal = new Color32(22, 25, 23, 255);
        public static readonly Color Steel = new Color32(56, 59, 53, 255);
        public static readonly Color Paper = new Color32(244, 231, 196, 255);
        public static readonly Color Muted = new Color32(192, 184, 156, 255);
        public static readonly Color Acid = new Color32(190, 239, 109, 255);
        public static readonly Color Brass = new Color32(238, 186, 100, 255);
        public static readonly Color Alert = new Color32(255, 139, 108, 255);
        private static Font font;

        public static RectTransform CreateCanvas(string name)
        {
            var root = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1280);
            scaler.matchWidthOrHeight = .5f;
            if (Object.FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return (RectTransform)root.transform;
        }

        public static RectTransform Child(RectTransform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Fill(rect);
            return rect;
        }

        public static void Fill(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void Place(RectTransform rect, float x, float y, float width, float height,
            float offsetX = 0, float offsetY = 0)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(x, y);
            rect.anchoredPosition = new Vector2(offsetX, offsetY);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static Image Image(RectTransform parent, string name, Color color, Sprite sprite = null)
        {
            var image = Child(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            image.preserveAspect = sprite != null;
            return image;
        }

        public static RawImage Picture(RectTransform parent, string name, Texture texture, AspectRatioFitter.AspectMode mode)
        {
            var rect = Child(parent, name);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            var fit = rect.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = (float)texture.width / texture.height;
            fit.aspectMode = mode;
            return image;
        }

        public static Text Label(RectTransform parent, string name, string value, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var text = Child(parent, name).gameObject.AddComponent<Text>();
            if (font == null)
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.font = font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = anchor;
            text.fontSize = size;
            text.text = value;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        public static FieldPlate Plate(RectTransform parent, string name, Color tint)
        {
            var plate = Child(parent, name).gameObject.AddComponent<FieldPlate>();
            plate.color = tint;
            plate.raycastTarget = false;
            return plate;
        }

        public static Button Button(RectTransform parent, string name, string caption, Color tint,
            UnityEngine.Events.UnityAction action, out Text label)
        {
            var plate = Plate(parent, name, tint);
            plate.raycastTarget = true;
            var button = plate.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(.94f, 1f, .80f),
                pressedColor = new Color(.68f, .78f, .58f),
                selectedColor = Color.white,
                disabledColor = new Color(.60f, .60f, .60f),
                colorMultiplier = 1f,
                fadeDuration = .07f
            };
            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;
            button.onClick.AddListener(action);
            label = Label(plate.rectTransform, "Caption", caption, 24, Paper);
            Fill(label.rectTransform, 7, 4, 7, 6);
            return button;
        }

        public static RectTransform SafeFrame(RectTransform canvas)
        {
            var safe = Child(canvas, "Safe Frame");
            safe.gameObject.AddComponent<FieldSafeFrame>();
            return safe;
        }
    }

    internal sealed class FieldSafeFrame : MonoBehaviour
    {
        private Rect previous;
        private Vector2Int previousSize;

        private void OnEnable() => Update();

        private void Update()
        {
            var area = Screen.safeArea;
            var size = new Vector2Int(Screen.width, Screen.height);
            if (size.x == 0 || size.y == 0 || (area == previous && size == previousSize))
                return;
            previous = area;
            previousSize = size;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(area.xMin / size.x, area.yMin / size.y);
            rect.anchorMax = new Vector2(area.xMax / size.x, area.yMax / size.y);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }

    // Drawn as one graphic so bevels, scanlines and rivets do not grow the layout hierarchy.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FieldPlate : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            CutCorner(mesh, rect, 9f, new Color32(18, 18, 16, 255), new Color32(18, 18, 16, 255));
            CutCorner(mesh, Inset(rect, 2), 7f, new Color32(117, 109, 87, 255), new Color32(50, 45, 38, 255));
            CutCorner(mesh, Inset(rect, 5), 4f, color * 1.17f, color * .67f);
            for (float y = rect.yMin + 10; y < rect.yMax - 7; y += 6)
                Quad(mesh, new Rect(rect.xMin + 7, y, rect.width - 14, 1), new Color(0, 0, 0, .12f));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? rect.xMin + 8 : rect.xMax - 12;
                float y = i < 2 ? rect.yMin + 7 : rect.yMax - 11;
                Quad(mesh, new Rect(x, y, 4, 4), new Color32(30, 27, 23, 255));
                Quad(mesh, new Rect(x, y + 2, 3, 2), new Color32(144, 123, 89, 255));
            }
        }

        private static Rect Inset(Rect r, float inset) =>
            Rect.MinMaxRect(r.xMin + inset, r.yMin + inset, r.xMax - inset, r.yMax - inset);

        private static void CutCorner(VertexHelper mesh, Rect r, float d, Color top, Color bottom)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(r.xMin + d, r.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax - d, r.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMin + d), bottom, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMax - d), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax - d, r.yMax), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin + d, r.yMax), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMax - d), top, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMin + d), bottom, Vector2.zero);
            for (int i = 1; i < 7; i++)
                mesh.AddTriangle(start, start + i, start + i + 1);
        }

        private static void Quad(VertexHelper mesh, Rect r, Color color)
        {
            var index = mesh.currentVertCount;
            mesh.AddVert(new Vector2(r.xMin, r.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMin), color, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMax, r.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }
}

