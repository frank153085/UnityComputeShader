using System.Collections.Generic;
using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter21
{
    public sealed class ReductionLab : BufferLesson
    {
        private readonly int[] sizes = { 9, 8, 1 };
        private readonly List<int[]> rows = new List<int[]>();
        private ComputeBuffer front, back;
        private int count, expected;
        private bool alternating;

        protected override void Setup()
        {
            count = sizes[0];
            alternating = false;
            front = new ComputeBuffer(sizes[0], sizeof(int));
            back = new ComputeBuffer(sizes[0], sizeof(int));
            view.Title("21", "并行归约求总和");
            view.Options(0, "输入数量", new[] { "9 项", "8 项", "1 项" }, 0,
                i => { count = sizes[i]; Restart(); });
            view.Options(1, "输入数列", new[] { "连续数", "交替正负" }, 0,
                i => { alternating = i == 1; Restart(); });
            view.Options(2, "推进归约", new[] { "重置", "下一轮", "算到底" }, 1,
                i => { if (i == 0) Restart(); else Advance(i == 2); });
            Restart(true);
        }

        private void Restart(bool firstRound = false)
        {
            var input = new int[count];
            expected = 0;
            for (int i = 0; i < count; i++)
            {
                input[i] = alternating && i % 2 == 1 ? -(i + 1) : i + 1;
                expected += input[i];
            }
            front.SetData(input);
            rows.Clear();
            rows.Add(input);
            if (firstRound) Advance(false);
            else Show();
        }

        private void Advance(bool finish)
        {
            int kernel = shader.FindKernel("ReducePairs");
            int length = rows[rows.Count - 1].Length;
            while (length > 1)
            {
                int nextLength = (length + 1) / 2;
                shader.SetInt("_InputCount", length);
                shader.SetBuffer(kernel, "_Input", front);
                shader.SetBuffer(kernel, "_Output", back);
                Dispatch1D(kernel, nextLength);
                (front, back) = (back, front);

                // 为面板保留每轮快照。下一轮的数据直接来自 GPU 上的 front。
                var snapshot = new int[nextLength];
                front.GetData(snapshot, 0, 0, nextLength);
                rows.Add(snapshot);
                length = nextLength;
                if (!finish) break;
            }
            Show();
        }

        private void Show()
        {
            int[] last = rows[rows.Count - 1];
            string result = last.Length == 1 ? $"GPU 总和 {last[0]}" : $"剩余 {last.Length} 项";
            board.Begin("相邻两项配成一对    /    橙色单项直接保留",
                $"CPU 总和 {expected}    ·    {result}\n每个有效线程输出一个部分和");
            board.Heading("逐轮配对", $"第 {rows.Count - 1} 轮");
            for (int r = 0; r < rows.Count; r++)
            {
                int[] row = rows[r];
                int y = 70 + 76 * r;
                board.Text(20, y, 440, (r == 0 ? "输入" : $"第 {r} 轮") + $"    /    {row.Length} 项", Soft, 15);
                for (int i = 0; i < row.Length; i++)
                {
                    int x = 240 - 24 * row.Length + 48 * i;
                    bool alone = row.Length % 2 == 1 && i == row.Length - 1;
                    Color color = row.Length == 1 ? Mint : alone ? Gold : i / 2 % 2 == 0 ? Blue : Soft;
                    board.Block(x, y + 32, 45, 37, color);
                    board.Center(x, y + 33, 45, row[i].ToString(), Ink, 19);
                }
            }
            if (last.Length > 1)
                board.Center(20, 423, 440, $"下一轮将得到 {(last.Length + 1) / 2} 项", Mint);
        }

        protected override void ReleaseResources()
        {
            front?.Release();
            back?.Release();
            front = back = null;
        }
    }
}
