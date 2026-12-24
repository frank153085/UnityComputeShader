using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ComputeShaderTutorial.Chapter01
{
    // 这个脚本只创建预览界面。学习 GPU 计算时先读 FirstCompute.cs。
    [RequireComponent(typeof(FirstCompute))]
    public class FirstComputePreview : MonoBehaviour
    {
        private FirstCompute lesson;
        private Canvas canvas;
        private RectTransform preview, controls;
        private RawImage image;
        private Text count, error, size;
        private Font font;
        private int lastCount = -1;

        private void Awake()
        {
            lesson = GetComponent<FirstCompute>();
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            canvas = new GameObject("Preview", typeof(Canvas), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 1f;
            if (EventSystem.current == null)
            {
                var events = new GameObject("Input", typeof(EventSystem), typeof(StandaloneInputModule));
                events.transform.SetParent(transform, false);
            }

            Color muted = new Color32(177, 194, 213, 255);
            preview = Box("Output", canvas.transform, 0, 0, 412, 448);
            image = Box("Texture", preview, 0, 18, 412, 412).gameObject.AddComponent<RawImage>();
            size = Label(preview, "_Result", 0, -211, 412, 16, muted);
            controls = Box("Controls", canvas.transform, 0, 0, 376, 292);
            Label(controls, "01     /     COMPUTE SHADER", 0, 127, 376, 16, new Color32(86, 231, 204, 255));
            Label(controls, "第一张 GPU 纹理", 0, 68, 376, 36, Color.white);
            Label(controls, "点击颜色，重新填充整张纹理。", 0, 19, 376, 19, muted);
            AddButton("青绿", -132, FirstCompute.Teal);
            AddButton("珊瑚", 0, new Color(1f, 0.16f, 0.10f, 1f));
            AddButton("蓝紫", 132, new Color(0.22f, 0.14f, 0.98f, 1f));
            count = Label(controls, "Dispatch", 0, -119, 376, 19, muted);
            error = Label(canvas.transform, "状态", 0, 0, 410, 18, Color.white);
        }

        private void OnEnable() => canvas.enabled = true;
        private void OnDisable() => canvas.enabled = false;

        private void LateUpdate()
        {
            // 参考尺寸固定，窗口变窄时切换为上下排列。
            Rect area = canvas.pixelRect;
            bool stack = area.width < area.height * 1.25f;
            canvas.scaleFactor = Mathf.Min(area.width / (stack ? 464 : 900), area.height / (stack ? 818 : 500));
            preview.anchoredPosition = stack ? new Vector2(0, 158) : new Vector2(-218, 0);
            controls.anchoredPosition = stack ? new Vector2(-18, -237) : new Vector2(236, 0);

            var output = lesson.Output;
            if (output == null || image.texture != output)
            {
                preview.gameObject.SetActive(output != null);
                controls.gameObject.SetActive(output != null);
                error.gameObject.SetActive(output == null);
                error.text = lesson.ErrorMessage ?? "请启用 First Compute 组件。";
                if (output == null)
                    return;

                // 直接显示 GPU 输出，不把像素复制回 CPU。
                image.texture = output;
                size.text = $"_Result      /      {output.width} × {output.height} px";
            }
            if (lastCount != lesson.DispatchCount)
            {
                lastCount = lesson.DispatchCount;
                count.text = $"Dispatch     /     已提交 {lastCount} 次";
            }
        }

        private void AddButton(string title, float x, Color color)
        {
            var box = Box(title, controls, x, -53, 112, 56);
            var background = box.gameObject.AddComponent<Image>();
            background.color = new Color32(46, 64, 88, 255);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => lesson.Fill(color));

            var swatch = Box("Swatch", box, -30, 0, 18, 18).gameObject.AddComponent<Image>();
            swatch.color = QualitySettings.activeColorSpace == ColorSpace.Linear ? color.gamma : color;
            swatch.raycastTarget = false;
            Label(box, title, 16, 0, 50, 18, Color.white);
        }

        private static RectTransform Box(string title, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private Text Label(Transform parent, string value, float x, float y, float width, int px, Color color)
        {
            var text = Box(value, parent, x, y, width, 60).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = px;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }
    }
}
