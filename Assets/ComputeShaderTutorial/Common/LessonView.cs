using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ComputeShaderTutorial
{
    // 仅负责预览、输入和布局。界面不读取 GPU 像素。
    public sealed class LessonView
    {
        private readonly Canvas canvas;
        private readonly RectTransform preview, controls;
        private readonly RawImage image, left;
        private readonly Text caption, details;
        private float rowSpacing;
        private readonly Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        private static readonly Color Muted = new Color32(176, 196, 216, 255);
        private static readonly Color Teal = new Color32(92, 232, 203, 255);
        private static readonly Color Idle = new Color32(44, 61, 83, 255);
        private static readonly Color Selected = new Color32(13, 120, 112, 255);

        public LessonView(Transform parent)
        {
            canvas = new GameObject("Lesson UI", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(parent, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1;
            if (EventSystem.current == null)
            {
                var input = new GameObject("Input", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(canvas.transform, false);
            }
            preview = Box("Output", canvas.transform, 0, 0, 480, 532);
            controls = Box("Controls", canvas.transform, 0, 0, 456, 532);
            image = Box("Image", preview, 0, 26, 480, 480).gameObject.AddComponent<RawImage>();
            left = Box("Reference", preview, -120, 26, 240, 480).gameObject.AddComponent<RawImage>();
            left.uvRect = new Rect(0, 0, 0.5f, 1);
            left.gameObject.SetActive(false);
            caption = Label(preview, "图像", -243, 17, Muted);
            details = Label(controls, "参数", -231, 17, Muted, 72);
            Resize();
        }

        public void Title(string chapter, string title, int rows = 3)
        {
            rowSpacing = rows == 4 ? 94 : 125;
            details.rectTransform.anchoredPosition = new Vector2(0, rows == 4 ? -240 : -225);
            Label(controls, chapter + "     /     COMPUTE SHADER", 252, 16, Teal);
            Label(controls, title, 205, 32, Color.white, 54);
        }

        public void Options(int row, string label, string[] options, int active, Action<int> select)
        {
            float y = 105 - rowSpacing * row;
            Label(controls, label, y + 42, 17, Muted);
            var items = new Image[options.Length];
            float step = 466f / items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                int index = i;
                var box = Box(options[i], controls, (i - (items.Length - 1) * 0.5f) * step, y, step - 10, 48);
                items[i] = box.gameObject.AddComponent<Image>();
                items[i].color = i == active ? Selected : Idle;
                var button = box.gameObject.AddComponent<Button>();
                button.targetGraphic = items[i];
                button.onClick.AddListener(() =>
                {
                    items[active].color = Idle;
                    active = index;
                    items[index].color = Selected;
                    select(index);
                });
                Label(box, options[i], 0, 17, Color.white).alignment = TextAnchor.MiddleCenter;
            }
        }

        public void Slider(int row, string label, int min, int max, int start, Action<int> change)
        {
            float y = 105 - rowSpacing * row;
            Text value = Label(controls, label + "    " + start, y + 42, 17, Muted);
            var box = Box(label, controls, 0, y, 456, 46);
            box.gameObject.AddComponent<Image>().color = Color.clear;
            var bar = Box("Track", box, 0, 0, 434, 6).gameObject.AddComponent<Image>();
            bar.color = Idle;
            var area = Box("Range", box, 0, 0, 432, 46);
            var handle = Box("Handle", area, 0, 0, 22, -12).gameObject.AddComponent<Image>();
            handle.color = Teal;
            var slider = box.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = true;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = start;
            slider.onValueChanged.AddListener(v =>
            {
                value.text = label + "    " + (int)v;
                change((int)v);
            });
        }

        // 缓冲区示例可在预览位置显示表格或图形。保留 RectTransform 作为容器。
        public RectTransform ShowBoard(string title, string info)
        {
            image.enabled = false;
            left.gameObject.SetActive(false);
            caption.text = title;
            details.text = info;
            return image.rectTransform;
        }

        // 可选的左半幅原图只影响预览。右半幅仍然对应输出的相同坐标。
        public void Show(Texture texture, string title, string info, Texture reference = null, Rect? uv = null)
        {
            image.enabled = true;
            image.texture = texture;
            image.uvRect = uv ?? new Rect(0, 0, 1, 1);
            float aspect = texture.width * image.uvRect.width / (texture.height * image.uvRect.height);
            image.rectTransform.sizeDelta = aspect >= 1 ? new Vector2(480, 480 / aspect) : new Vector2(480 * aspect, 480);
            left.gameObject.SetActive(reference != null);
            left.texture = reference;
            caption.text = title;
            details.text = info;
        }

        public void Resize()
        {
            Rect area = canvas.pixelRect;
            bool stack = area.width < area.height * 1.24f;
            canvas.scaleFactor = Mathf.Max(0.01f, Mathf.Min(area.width / (stack ? 532 : 1056),
                                                           area.height / (stack ? 1140 : 608)));
            preview.anchoredPosition = stack ? new Vector2(0, 278) : new Vector2(-252, 0);
            controls.anchoredPosition = stack ? new Vector2(-12, -278) : new Vector2(264, 0);
        }

        public void ShowError(string message)
        {
            controls.gameObject.SetActive(false);
            preview.gameObject.SetActive(false);
            var box = Box("Error", canvas.transform, 0, 0, 460, 200);
            Label(box, message, 0, 18, Color.white, 200);
        }

        public void Dispose()
        {
            if (canvas == null)
                return;
            canvas.gameObject.SetActive(false);
            Object.Destroy(canvas.gameObject);
        }

        private static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private Text Label(RectTransform parent, string title, float y, int size, Color color, int height = 32)
        {
            var text = Box(title, parent, 0, y, parent.sizeDelta.x, height).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.raycastTarget = false;
            text.text = title;
            return text;
        }
    }
}
