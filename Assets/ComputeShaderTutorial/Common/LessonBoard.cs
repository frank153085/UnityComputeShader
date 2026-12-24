using UnityEngine;
using UnityEngine.UI;

namespace ComputeShaderTutorial
{
    // 在 480 × 480 的局部坐标里画数据。左上角为原点，所有元素都不接收鼠标事件。
    public sealed class LessonBoard
    {
        public static readonly Color Ink = new Color32(16, 25, 41, 255);
        public static readonly Color Slate = new Color32(34, 52, 77, 255);
        public static readonly Color Line = new Color32(53, 76, 104, 255);
        public static readonly Color Soft = new Color32(166, 190, 216, 255);
        public static readonly Color Mint = new Color32(92, 232, 203, 255);
        public static readonly Color Gold = new Color32(255, 190, 100, 255);
        public static readonly Color Blue = new Color32(114, 160, 255, 255);

        private readonly LessonView view;
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private RectTransform root;

        public LessonBoard(LessonView view) { this.view = view; }

        public void Begin(string caption, string info)
        {
            if (root != null)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            var panel = view.ShowBoard(caption, info);
            root = Node(panel, "Board", 0, 0, 480, 480);
            Block(0, 0, 480, 480, new Color32(23, 36, 56, 255));
        }

        private static RectTransform Node(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
            return rect;
        }

        public void Block(float x, float y, float w, float h, Color color)
        {
            if (w <= 0 || h <= 0) return;
            var item = Node(root, "Block", x, y, w, h).gameObject.AddComponent<Image>();
            item.color = color;
            item.raycastTarget = false;
        }

        public void Text(float x, float y, float w, string value, Color color, int size = 18,
                         TextAnchor align = TextAnchor.MiddleLeft)
        {
            var item = Node(root, value, x, y, w, size + 15).gameObject.AddComponent<Text>();
            item.font = font;
            item.fontSize = size;
            item.text = value;
            item.alignment = align;
            item.color = color;
            item.raycastTarget = false;
        }

        public void Center(float x, float y, float w, string value, Color color, int size = 18)
            => Text(x, y, w, value, color, size, TextAnchor.MiddleCenter);

        public void Heading(string label, string value)
        {
            Text(20, 13, 292, label, Color.white, 22);
            Text(278, 14, 182, value, Mint, 19, TextAnchor.MiddleRight);
            Block(20, 61, 440, 1, Line);
        }
    }
}
