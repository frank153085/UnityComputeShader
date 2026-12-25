using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter19
{
    public sealed class TileLab : BufferLesson
    {
        private int count, radius, directReads, tiledReads, matches;
        private bool impulse;
        private int[] input, direct, tiled;

        protected override void Setup()
        {
            count = 16;
            radius = 1;
            impulse = false;
            view.Title("19", "一组线程共用一段输入");
            view.Options(0, "输入长度", new[] { "16 项", "13 项" }, 0,
                i => { count = i == 0 ? 16 : 13; Compare(); });
            view.Options(1, "卷积窗口", new[] { "半径 1", "半径 2" }, 0,
                i => { radius = i + 1; Compare(); });
            view.Options(2, "输入形状", new[] { "阶跃", "单点" }, 0,
                i => { impulse = i == 1; Compare(); });
            Compare();
        }

        private void Compare()
        {
            input = new int[count];
            for (int i = 0; i < count; i++)
                input[i] = impulse ? (i == 8 ? 9 : 0) : (i < 8 ? 1 : 4);

            using (var source = new ComputeBuffer(count, sizeof(int)))
            using (var output = new ComputeBuffer(count, sizeof(int)))
            {
                source.SetData(input);
                shader.SetInt("_Radius", radius);
                direct = Run("Direct", source, output);
                tiled = Run("Tiled", source, output);
            }

            // 对照独立的 CPU 计算，避免两个入口碰巧犯了同一个错误。
            matches = 0;
            for (int i = 0; i < count; i++)
            {
                int sum = 0;
                for (int j = i - radius; j <= i + radius; j++)
                    sum += input[Mathf.Clamp(j, 0, count - 1)];
                if (direct[i] == sum && tiled[i] == sum) matches++;
            }

            // 根据源码推导 _Input 取值次数，包括最后一组的边界复制。
            int kernel = shader.FindKernel("Tiled");
            shader.GetKernelThreadGroupSizes(kernel, out uint x, out _, out _);
            int width = (int)x;
            int groups = (count + width - 1) / width;
            directReads = count * (2 * radius + 1);
            tiledReads = groups * (width + 2 * radius);
            Show(width);
        }

        private int[] Run(string name, ComputeBuffer source, ComputeBuffer output)
        {
            // 本例的窗口和非负。先填 -1，避免漏写时保留另一个入口的正确值。
            var data = new int[count];
            for (int i = 0; i < count; i++) data[i] = -1;
            output.SetData(data);
            int kernel = shader.FindKernel(name);
            shader.SetBuffer(kernel, "_Input", source);
            shader.SetBuffer(kernel, "_Output", output);
            Dispatch1D(kernel, count);
            output.GetData(data);
            return data;
        }

        private void Show(int width)
        {
            board.Begin("橙线为组边界    /    浅色列需要读相邻组的输入",
                $"每组 {width} 线程    ·    每个输出累加 {2 * radius + 1} 项\n每组缓存 {width + 2 * radius} 项    ·    读取次数按代码推算");
            board.Heading("一维卷积   /   窗口求和", $"一致   {matches} / {count}");
            Row(79, "输入", input, Soft, width);
            Row(169, "直接读取", direct, Blue, width);
            Row(259, "组内缓存", tiled, Mint, width);
            board.Text(20, 349, 440, "从输入缓冲区取值的次数", Color.white, 17);
            Bar(387, "直接", directReads, Blue);
            Bar(425, "缓存", tiledReads, Mint);
        }

        private void Row(int y, string name, int[] data, Color color, int width)
        {
            board.Text(20, y, 440, name, Soft, 16);
            float step = 440f / count;
            for (int i = 0; i < count; i++)
            {
                float x = 20 + i * step;
                bool cross = i >= width - radius && i < width + radius;
                board.Block(x + 1, y + 34, step - 2, 38, cross ? color : Slate);
                board.Center(x, y + 36, step, data[i].ToString(), cross ? Ink : color, 17);
            }
            board.Block(19 + width * step, y + 29, 2, 48, Gold);
        }

        private void Bar(int y, string name, int reads, Color color)
        {
            board.Text(20, y, 56, name, Soft, 16);
            board.Block(80, y + 9, 320f * reads / directReads, 14, color);
            board.Center(408, y, 54, reads.ToString(), color, 18);
        }
    }
}
