using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace ComputeShaderTutorial.Chapter17
{
    public sealed class GroupTiming : BufferLesson
    {
        private struct Sample
        {
            public int x, y, groupsX, groupsY, matches;
            public double submitMs, readMs;
        }

        private const int Repeats = 5;
        private readonly string[] kernels = { "Grid8x8", "Grid16x4", "Grid16x16" };
        private readonly Sample[] samples = new Sample[3];
        private int width, height, focus;

        protected override void Setup()
        {
            width = 257;
            height = 129;
            focus = 0;
            view.Title("17", "同一任务，三种线程组");
            view.Options(0, "工作量    /    改变后重测三种配置", new[] { "257 × 129", "512 × 256" }, 0,
                i => { width = i == 0 ? 257 : 512; height = i == 0 ? 129 : 256; Measure(); });
            view.Options(1, "查看覆盖范围    /    只切换高亮行", new[] { "8 × 8", "16 × 4", "16 × 16" }, 0,
                i => { focus = i; Show(); });
            view.Options(2, "每项预热一次    /    再取五次平均", new[] { "重新测量" }, 0, i => Measure());
            Measure();
        }

        private void Measure()
        {
            var values = new int[width * height];
            var timer = new Stopwatch();
            using (var output = new ComputeBuffer(values.Length, sizeof(int)))
            {
                shader.SetInts("_Size", width, height);
                for (int k = 0; k < kernels.Length; k++)
                {
                    int kernel = shader.FindKernel(kernels[k]);
                    shader.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out _);
                    var s = new Sample { x = (int)x, y = (int)y, matches = values.Length };
                    s.groupsX = Mathf.CeilToInt(width / (float)x);
                    s.groupsY = Mathf.CeilToInt(height / (float)y);
                    shader.SetBuffer(kernel, "_Output", output);

                    // 第 0 轮先预热。每轮写入哨兵，避免漏写时沿用上一轮的正确结果。
                    for (int run = 0; run <= Repeats; run++)
                    {
                        for (int i = 0; i < values.Length; i++) values[i] = -1;
                        output.SetData(values);
                        timer.Restart();
                        shader.Dispatch(kernel, s.groupsX, s.groupsY, 1);
                        timer.Stop();
                        double submit = timer.Elapsed.TotalMilliseconds;

                        timer.Restart();
                        output.GetData(values);
                        timer.Stop();
                        if (run == 0) continue;
                        s.submitMs += submit / Repeats;
                        s.readMs += timer.Elapsed.TotalMilliseconds / Repeats;

                        // 放在计时区间外。记录五轮中匹配元素数最少的那一轮。
                        int matches = 0;
                        for (int i = 0; i < values.Length; i++)
                            if (values[i] == 3 * (i % width) + 5 * (i / width) + 1) matches++;
                        s.matches = Mathf.Min(s.matches, matches);
                    }
                    samples[k] = s;
                }
            }
            Show();
        }

        private void Show()
        {
            Sample current = samples[focus];
            int w = current.x * current.groupsX, h = current.y * current.groupsY;
            board.Begin("CPU 端的调用耗时    /    不等于 GPU 内核时间",
                $"Dispatch ({current.groupsX}, {current.groupsY}, 1)    ·    覆盖 {w} × {h}\n" +
                $"每组 {current.x * current.y} 个线程    ·    提前返回 {w * h - width * height} 个");
            board.Heading("固定工作量", $"{width * height} 项");
            board.Text(33, 71, 125, "每组尺寸", Soft, 17);
            board.Text(165, 71, 128, "提交 ms", Soft, 17);
            board.Text(300, 71, 145, "回读 ms", Soft, 17);
            for (int i = 0; i < samples.Length; i++)
            {
                Sample s = samples[i];
                int y = 114 + i * 88;
                board.Block(18, y, 444, 77, i == focus ? Line : Slate);
                board.Block(18, y, 5, 77, i == focus ? Mint : Blue);
                board.Text(33, y + 3, 125, $"{s.x} × {s.y}", Color.white, 20);
                board.Text(165, y + 3, 128, $"{s.submitMs:F4}", Mint, 20);
                board.Text(300, y + 3, 145, $"{s.readMs:F4}", Gold, 20);
                board.Text(33, y + 40, 407, $"{s.groupsX * s.groupsY} 组    /    一致 {s.matches} / {width * height}",
                    s.matches == width * height ? Soft : Gold, 16);
            }
            board.Text(20, 387, 440, "验证公式    /    3x + 5y + 1", Color.white, 19);
            board.Text(20, 426, 440, "已排除预热与 CPU 逐项核对时间", Soft, 16);
        }
    }
}
