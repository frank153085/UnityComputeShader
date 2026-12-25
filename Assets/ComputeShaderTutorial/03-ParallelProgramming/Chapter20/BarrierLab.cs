using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter20
{
    public sealed class BarrierLab : BufferLesson
    {
        private const int Width = 4;
        private readonly int[] input = { 1, 2, 3, 4, 5, 6, 7, 8 };
        private int stage, shift, focus;
        private int[] flipped, result;

        protected override void Setup()
        {
            stage = 0;
            shift = 1;
            focus = 4;
            view.Title("20", "同步能管到哪一组");
            view.Options(0, "执行到哪一步", new[] { "只做第一步", "做完两步" }, 0,
                i => { stage = i; Run(); });
            view.Options(1, "第二步循环右移", new[] { "1 格", "2 格", "4 格" }, 0,
                i => { shift = 1 << i; Run(); });
            view.Options(2, "追踪输出位置", new[] { "下标 0", "下标 4", "下标 7" }, 1,
                i => { focus = i == 0 ? 0 : i == 1 ? 4 : 7; Show(); });
            Run();
        }

        private void Run()
        {
            int n = input.Length;
            flipped = new int[n];
            result = null;
            using (var source = new ComputeBuffer(n, sizeof(int)))
            using (var middle = new ComputeBuffer(n, sizeof(int)))
            {
                source.SetData(input);
                int flip = shader.FindKernel("FlipGroup");
                shader.SetBuffer(flip, "_Input", source);
                shader.SetBuffer(flip, "_Flipped", middle);
                Dispatch1D(flip, n);

                if (stage == 1)
                {
                    using (var output = new ComputeBuffer(n, sizeof(int)))
                    {
                        int move = shader.FindKernel("Shift");
                        shader.SetInt("_Shift", shift);
                        shader.SetBuffer(move, "_Previous", middle);
                        shader.SetBuffer(move, "_Output", output);
                        Dispatch1D(move, n);

                        result = new int[n];
                        output.GetData(result);
                    }
                }
                // 调度之间不需要 CPU 回读，中间结果留到最后才取回展示。
                middle.GetData(flipped);
            }
            Show();
        }

        private void Show()
        {
            int mid = stage == 0 ? focus : (focus + input.Length - shift) % input.Length;
            int src = mid / Width * Width + (Width - 1 - mid % Width);
            bool cross = mid / Width != focus / Width;
            string path = $"输入 [{src}]    →    中间 [{mid}]";
            if (stage == 1) path += $"    →    输出 [{focus}]";
            string status = stage == 0 ? "只在组内交换" : cross ? "第二步跨组读取" : "第二步本项同组";
            board.Begin("橙色高亮同一个值    /    中线分开两个线程组",
                $"第一步组内反转    ·    每组 {Width} 个线程\n第二步循环右移 {shift} 格    ·    共 {stage + 1} 次调度");
            board.Heading("追踪数字 " + input[src], status);
            board.Center(20, 70, 220, "组 0", Blue);
            board.Center(240, 70, 220, "组 1", Mint);
            for (int i = 0; i < input.Length; i++)
                board.Center(20 + 55 * i, 101, 55, i.ToString(), Soft, 15);
            board.Block(239, 78, 2, 320, Line);
            Row(136, "输入", input, src);
            Row(226, "第一步    /    组内反转", flipped, mid);
            Row(316, stage == 1 ? "第二步    /    循环右移" : "第二步    /    尚未调度", result, focus);
            board.Center(12, 421, 456, path, Gold, 17);
        }

        private void Row(int y, string title, int[] data, int selected)
        {
            board.Text(20, y, 440, title, Soft, 16);
            for (int i = 0; i < input.Length; i++)
            {
                int x = 20 + i * 55;
                bool active = data != null && i == selected;
                board.Block(x + 3, y + 34, 49, 44, data == null ? Ink : active ? Gold : Slate);
                if (data != null)
                    board.Center(x, y + 37, 55, data[i].ToString(), active ? Ink : i < Width ? Blue : Mint, 21);
            }
        }
    }
}
