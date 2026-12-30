using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter38
{
    public sealed class DepthPyramid : BufferLesson
    {
        private const int ProbeX = 4, ProbeY = 6;
        private HiZLevels pyramid;
        private float[] depths;
        private int level, wallX;
        private bool reversed;

        protected override void Setup()
        {
            level = 1;
            wallX = 4;
            reversed = false;
            pyramid = new HiZLevels();
            depths = new float[pyramid.Depth.count];
            view.Title("38", "深度金字塔的五级台阶");
            view.Options(0, "查看层级    /    L0 是原始深度", new[] { "L0", "L1", "L2", "L3", "L4" }, 1,
                i => { level = i; Show(); });
            view.Options(1, "深度编码    /    用相同的场景作对照", new[] { "正向", "反向" }, 0,
                i => { reversed = i == 1; Build(); });
            view.Options(2, "中间墙面的位置", new[] { "左移", "居中", "右移" }, 1,
                i => { wallX = 1 + 3 * i; Build(); });
            Build();
        }

        private void Build()
        {
            pyramid.Build(shader, wallX, reversed);
            // 一次取回五级深度供教学面板显示。切换层级时无需重新生成。
            pyramid.Depth.GetData(depths);
            Show();
        }

        private void Show()
        {
            int width = HiZLevels.Side >> level;
            int start = HiZLevels.Offset(level);
            int x = ProbeX >> level, y = ProbeY >> level;
            float probe = depths[start + y * width + x];
            string rule = reversed ? "近 1 远 0    ·    取最小" : "近 0 远 1    ·    取最大";
            board.Begin("数字 = 存储深度 × 100    /    金框追踪 (4, 6)",
                $"{rule}\nL{level} 的 ({x}, {y})    ·    存储值 {probe:F2}");
            board.Heading($"L{level}    /    {width} × {width}", $"{width * width} 个格子");

            int step = 384 / width;
            int font = Mathf.Clamp(step / 2, 11, 32);
            for (int row = 0; row < width; row++)
            for (int col = 0; col < width; col++)
            {
                int px = 48 + col * step, py = 78 + (width - 1 - row) * step;
                float z = depths[start + row * width + col];
                float distance = reversed ? 1f - z : z;
                Color fill = distance < 0.4f ? Mint : distance < 0.7f ? Blue :
                    distance < 0.9f ? (Color)new Color32(132, 119, 199, 255) : Slate;
                bool focus = col == x && row == y;
                int border = focus ? Mathf.Min(5, step / 10) : 0;
                if (focus) board.Block(px, py, step - 1, step - 1, Gold);
                board.Block(px + border, py + border, step - 1 - border * 2, step - 1 - border * 2, fill);
                board.Center(px, py + (step - font - 15) * 0.5f, step - 1,
                    Mathf.RoundToInt(100 * z).ToString(), distance > 0.9f ? Soft : Ink, font);
            }
        }

        protected override void ReleaseResources()
        {
            pyramid?.Dispose();
            pyramid = null;
        }
    }
}
