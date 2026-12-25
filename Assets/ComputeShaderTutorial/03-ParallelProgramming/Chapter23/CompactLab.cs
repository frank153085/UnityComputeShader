using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter23
{
    public sealed class CompactLab : BufferLesson
    {
        private readonly int[] input = { 7, 2, 9, 4, 7, 8, 6, 0 };
        private readonly int[] thresholds = { 0, 5, 9, 10 };
        private int threshold, stage, count;
        private int[] flags, offsets;
        private Vector2Int[] result;

        protected override void Setup()
        {
            threshold = 5;
            stage = 0;
            view.Title("23", "保留顺序的流压缩");
            view.Options(0, "保留大于等于阈值的数", new[] { "0", "5", "9", "10" }, 1,
                i => { threshold = thresholds[i]; Compact(); });
            view.Options(1, "观察阶段", new[] { "标记", "前缀", "写入" }, 0,
                i => { stage = i; Show(); });
            view.Options(2, "从原始输入重新开始", new[] { "重新计算" }, 0, i => Compact());
            Compact();
        }

        private void Compact()
        {
            int n = input.Length;
            using (var values = new ComputeBuffer(n, sizeof(int)))
            using (var mask = new ComputeBuffer(n, sizeof(int)))
            using (var a = new ComputeBuffer(n, sizeof(int)))
            using (var b = new ComputeBuffer(n, sizeof(int)))
            using (var targets = new ComputeBuffer(n, sizeof(int)))
            using (var packed = new ComputeBuffer(n, 2 * sizeof(int)))
            using (var length = new ComputeBuffer(1, sizeof(int)))
            {
                values.SetData(input);
                int mark = shader.FindKernel("Mark");
                shader.SetInt("_Threshold", threshold);
                shader.SetBuffer(mark, "_Values", values);
                shader.SetBuffer(mark, "_Mask", mask);
                Dispatch1D(mark, n);

                // 保留原始标记，扫描时只轮换 a、b。第一轮直接读取 mask。
                int scan = shader.FindKernel("ScanStep");
                ComputeBuffer source = mask, destination = a;
                for (int gap = 1; gap < n; gap *= 2)
                {
                    shader.SetInt("_Gap", gap);
                    shader.SetBuffer(scan, "_Input", source);
                    shader.SetBuffer(scan, "_Output", destination);
                    Dispatch1D(scan, n);
                    source = destination;
                    destination = source == a ? b : a;
                }

                int scatter = shader.FindKernel("Scatter");
                shader.SetBuffer(scatter, "_Values", values);
                shader.SetBuffer(scatter, "_Flags", mask);
                shader.SetBuffer(scatter, "_Inclusive", source);
                shader.SetBuffer(scatter, "_Offsets", targets);
                shader.SetBuffer(scatter, "_Result", packed);
                shader.SetBuffer(scatter, "_Length", length);
                Dispatch1D(scatter, n);

                // 展示用回读全部放在计算之后。只读取有效输出，跳过未写入的尾部。
                flags = new int[n];
                offsets = new int[n];
                var size = new int[1];
                mask.GetData(flags);
                targets.GetData(offsets);
                length.GetData(size);
                count = size[0];
                result = new Vector2Int[count];
                if (count > 0) packed.GetData(result, 0, 0, count);
            }
            Show();
        }

        private void Show()
        {
            board.Begin("青色为命中元素    /    输出下方保留原下标",
                $"输入 {input.Length} 项    ·    有效输出 {count} 项\n标记 1 轮    ·    扫描 3 轮    ·    写入 1 轮");
            board.Heading("稳定压缩", $"阈值 ≥ {threshold}");
            board.Text(20, 71, 440, "原下标与输入值", Soft, 16);
            board.Text(20, 180, 440, "保留标记    /    1 表示保留", Soft, 16);
            board.Text(20, 259, 440, "排除当前的前缀和    /    仅命中项写入", Soft, 16);
            board.Text(20, 338, 440, "紧凑输出    /    值与原下标", Soft, 16);
            for (int i = 0; i < input.Length; i++)
            {
                int x = 20 + 55 * i;
                bool hit = flags[i] == 1;
                board.Center(x, 104, 51, i.ToString(), Soft, 14);
                Cell(x, 134, input[i], hit ? Mint : Soft);
                Cell(x, 211, flags[i], hit ? Mint : Soft);
                if (stage >= 1) Cell(x, 290, offsets[i], hit ? Gold : Soft);
                else board.Block(x, 290, 51, 39, Ink);
                if (stage == 2 && i < count)
                {
                    Cell(x, 372, result[i].x, Mint);
                    board.Center(x, 414, 51, result[i].y.ToString(), Gold, 15);
                }
                else board.Block(x, 372, 51, 39, Ink);
            }
            if (stage == 2 && count == 0) board.Center(20, 414, 440, "没有命中项", Gold, 16);
        }

        private void Cell(int x, int y, int value, Color color)
        {
            board.Block(x, y, 51, 39, Slate);
            board.Center(x, y + 2, 51, value.ToString(), color, 20);
        }
    }
}
