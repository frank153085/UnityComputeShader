using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ComputeShaderTutorial.Chapter02
{
    // 本脚本只搭建界面。通道提取在 ChannelLab.compute 里完成。
    [RequireComponent(typeof(ChannelLab))]
    public class ChannelPreview : MonoBehaviour
    {
        private static readonly Color[] Presets =
        {
            ChannelLab.Coral,
            new Color(0.05f, 0.75f, 0.50f),
            new Color(0.25f, 0.10f, 1f)
        };
        private static readonly Color Muted = new Color32(181, 197, 216, 255);
        private static readonly Color Accent = new Color32(89, 231, 205, 255);

        private ChannelLab lab;
        private Canvas canvas;
        private Font font;
        private RectTransform preview, controls;
        private RawImage image;
        private Texture2D checker;
        private Text input, mode, error;
        private Image[] colors, alphas, channels;
        private Color lastColor;
        private int lastChannel = -1;

        private void Awake()
        {
            lab = GetComponent<ChannelLab>();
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

            preview = Box("Output", canvas.transform, 0, 0, 424, 472);
            AddCheckerboard();
            image = Box("Result", preview, 0, 24, 424, 424).gameObject.AddComponent<RawImage>();
            Label(preview, "_Result     /     512 × 512 px", -221, 16, Muted);

            controls = Box("Controls", canvas.transform, 0, 0, 424, 472);
            Label(controls, "02     /     COMPUTE SHADER", 222, 16, Accent);
            Label(controls, "观察 RGBA 通道", 167, 36, Color.white);
            input = Label(controls, "_Color", 102, 19, Muted);
            colors = Row(new[] { "珊瑚", "青绿", "蓝紫" }, 53, SelectColor);
            Label(controls, "输入 Alpha    /    不透明度", -16, 18, Muted);
            alphas = Row(new[] { "0", "0.25", "0.5", "0.75", "1" }, -64, SelectAlpha);
            mode = Label(controls, "_Channel", -136, 18, Muted);
            channels = Row(new[] { "原色", "R", "G", "B", "A" }, -185,
                index => lab.Render(lab.InputColor, index));
            error = Label((RectTransform)canvas.transform, "状态", 0, 18, Color.white);
            error.rectTransform.sizeDelta = new Vector2(424, 90);
            error.alignment = TextAnchor.MiddleCenter;
        }

        private void SelectColor(int index)
        {
            Color color = Presets[index];
            color.a = lab.InputColor.a; // 只换 RGB，保留正在观察的 Alpha 和通道。
            lab.Render(color, lab.Channel);
        }

        private void SelectAlpha(int index)
        {
            Color color = lab.InputColor;
            color.a = index * 0.25f;
            lab.Render(color, lab.Channel);
        }

        private void LateUpdate()
        {
            Rect area = canvas.pixelRect;
            bool stack = area.width < area.height * 1.2f;
            canvas.scaleFactor = Mathf.Min(area.width / (stack ? 476 : 980), area.height / (stack ? 1024 : 544));
            preview.anchoredPosition = stack ? new Vector2(0, 254) : new Vector2(-238, 0);
            controls.anchoredPosition = stack ? new Vector2(0, -256) : new Vector2(238, 0);

            bool ready = lab.Output != null;
            preview.gameObject.SetActive(ready);
            controls.gameObject.SetActive(ready);
            error.gameObject.SetActive(!ready);
            if (!ready)
            {
                error.text = lab.ErrorMessage ?? "请启用 Channel Lab 组件。";
                return;
            }

            // RawImage 直接使用 GPU 输出。下面的数值是输入参数，不需要 GPU 回读。
            image.texture = lab.Output;
            Color c = lab.InputColor;
            if (lastChannel == lab.Channel && lastColor == c)
                return;

            input.text = $"_Color = ({c.r:F2}, {c.g:F2}, {c.b:F2}, {c.a:F2})";
            mode.text = $"输出模式    /    _Channel = {lab.Channel}";
            int preset = System.Array.FindIndex(Presets, p => p.r == c.r && p.g == c.g && p.b == c.b);
            Highlight(colors, preset);
            Highlight(alphas, Mathf.RoundToInt(c.a * 4));
            Highlight(channels, lab.Channel);
            lastColor = c;
            lastChannel = lab.Channel;
        }

        // 棋盘格是预览的底图，不参与计算。Alpha 变小，底图就更明显。
        private void AddCheckerboard()
        {
            checker = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            checker.filterMode = FilterMode.Point;
            checker.wrapMode = TextureWrapMode.Repeat;
            Color dark = new Color32(56, 70, 89, 255);
            Color light = new Color32(145, 163, 182, 255);
            checker.SetPixels(new[] { dark, light, light, dark });
            checker.Apply();
            var background = Box("Checker", preview, 0, 24, 424, 424).gameObject.AddComponent<RawImage>();
            background.texture = checker;
            background.uvRect = new Rect(0, 0, 6, 6);
        }

        private Image[] Row(string[] titles, float y, System.Action<int> select)
        {
            var buttons = new Image[titles.Length];
            float step = 434f / titles.Length;
            for (int i = 0; i < titles.Length; i++)
            {
                int index = i;
                float x = (i - (titles.Length - 1) / 2f) * step;
                var box = Box(titles[i], controls, x, y, step - 10, 54);
                buttons[i] = box.gameObject.AddComponent<Image>();
                var button = box.gameObject.AddComponent<Button>();
                button.targetGraphic = buttons[i];
                button.onClick.AddListener(() => select(index));
                Label(box, titles[i], 0, 20, Color.white).alignment = TextAnchor.MiddleCenter;
            }
            return buttons;
        }

        private static void Highlight(Image[] buttons, int selected)
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].color = i == selected ? new Color32(13, 121, 114, 255) : new Color32(46, 64, 88, 255);
        }

        private Text Label(RectTransform parent, string title, float y, int size, Color color)
        {
            var text = Box(title, parent, 0, y, parent.sizeDelta.x, 56).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.raycastTarget = false;
            text.text = title;
            return text;
        }

        private static RectTransform Box(string title, Transform parent, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(title, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private void OnEnable() => canvas.gameObject.SetActive(true);
        private void OnDisable() => canvas.gameObject.SetActive(false);
        private void OnDestroy() => Destroy(checker);
    }
}
