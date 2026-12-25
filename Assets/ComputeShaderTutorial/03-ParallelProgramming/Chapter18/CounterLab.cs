using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter18
{
    public sealed class CounterLab : BufferLesson
    {
        private readonly int[] amounts = { 1, 64, 4096 };
        private readonly int[] plain = new int[6], atomic = new int[6];
        private int count;
        private bool relative;

        protected override void Setup()
        {
            count = 4096;
            relative = false;
            view.Title("18", "同一计数器，六轮实验");
            view.Options(0, "参与加一的线程数", new[] { "1", "64", "4 096" }, 2,
                i => { count = amounts[i]; Run(); });
            view.Options(1, "数值显示    /    使用同一批结果", new[] { "计数", "与期望之差" }, 0,
                i => { relative = i == 1; Show(); });
            view.Options(2, "每个入口每轮都从零开始", new[] { "重跑六轮" }, 0, i => Run());
            Run();
        }

        private void Run()
        {
            int ordinary = shader.FindKernel("Ordinary");
            int safe = shader.FindKernel("Atomic");
            using (var counter = new ComputeBuffer(1, sizeof(int)))
            {
                shader.SetBuffer(ordinary, "_Counter", counter);
                shader.SetBuffer(safe, "_Counter", counter);
                var value = new int[1];
                for (int round = 0; round < plain.Length; round++)
                {
                    plain[round] = CountOnce(ordinary, counter, value);
                    atomic[round] = CountOnce(safe, counter, value);
                }
            }
            Show();
        }

        private int CountOnce(int kernel, ComputeBuffer counter, int[] value)
        {
            value[0] = 0;
            counter.SetData(value);
            Dispatch1D(kernel, count);
            counter.GetData(value);
            return value[0];
        }

        private void Show()
        {
            int correct = 0, same = 0;
            for (int i = 0; i < plain.Length; i++)
            {
                if (atomic[i] == count) correct++;
                if (plain[i] == count) same++;
            }
            board.Begin("条长表示实测值占期望的比例    /    每轮单独清零",
                $"等于期望的轮数    ·    普通 {same}/6    ·    原子 {correct}/6\n普通写入即使偶然相等也不能保证正确");
            board.Heading("共享地址 [0]", $"期望 {count}");
            board.Center(16, 76, 56, "轮次", Soft, 16);
            board.Center(78, 76, 178, "普通加法", Gold, 17);
            board.Center(272, 76, 185, "原子加法", Mint, 17);
            for (int i = 0; i < plain.Length; i++)
            {
                int y = 120 + i * 57;
                board.Center(16, y, 56, (i + 1).ToString(), Soft);
                Plot(78, y, plain[i], Gold);
                Plot(275, y, atomic[i], Mint);
            }
        }

        private void Plot(int x, int y, int value, Color color)
        {
            board.Center(x, y, 178, (relative ? value - count : value).ToString(), Color.white, 19);
            board.Block(x, y + 37, 178, 5, Line);
            board.Block(x, y + 37, 178 * Mathf.Clamp01((float)value / count), 5, color);
        }
    }
}
