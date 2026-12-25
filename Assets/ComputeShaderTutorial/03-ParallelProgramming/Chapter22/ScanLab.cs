using System.Collections.Generic;
using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter22
{
    public sealed class ScanLab : BufferLesson
    {
        private readonly int[] input = { 3, 1, 4, 1, 5, 9, 2, 6 };
        private readonly List<int[]> rows = new List<int[]>();
        private ComputeBuffer front, back;
        private int count, gap;
        private bool exclusive;

        protected override void Setup()
        {
            count = input.Length;
            exclusive = false;
            front = new ComputeBuffer(input.Length, sizeof(int));
            back = new ComputeBuffer(input.Length, sizeof(int));
            view.Title("22", "并行前缀和");
            view.Options(0, "输入数量", new[] { "8 项", "7 项" }, 0,
                i => { count = input.Length - i; Restart(); });
            view.Options(1, "求和范围", new[] { "含当前", "不含当前" }, 0,
                i => { exclusive = i == 1; Restart(); });
            view.Options(2, "推进扫描", new[] { "重置", "下一轮", "算到底" }, 1,
                i => { if (i == 0) Restart(); else Advance(i == 2); });
            Restart(true);
        }

        private void Restart(bool firstRound = false)
        {
            // 两种前缀和只在初始行不同。排除当前时，首项补 0，其余右移一格。
            var seed = new int[count];
            for (int i = 0; i < count; i++)
                seed[i] = exclusive ? (i == 0 ? 0 : input[i - 1]) : input[i];
            front.SetData(seed);
            rows.Clear();
            rows.Add(seed);
            gap = 1;
            if (firstRound) Advance(false);
            else Show();
        }

        private void Advance(bool finish)
        {
            int kernel = shader.FindKernel("ScanStep");
            while (gap < count)
            {
                shader.SetInt("_Gap", gap);
                shader.SetBuffer(kernel, "_Input", front);
                shader.SetBuffer(kernel, "_Output", back);
                Dispatch1D(kernel, count);
                (front, back) = (back, front);

                // 这里的读回只用于展示。数据本身通过交换前后两块缓冲区传递。
                var snapshot = new int[count];
                front.GetData(snapshot);
                rows.Add(snapshot);
                gap *= 2;
                if (!finish) break;
            }
            Show();
        }

        private void Show()
        {
            int expected = 0;
            for (int i = 0; i < (exclusive ? count - 1 : count); i++) expected += input[i];
            string next = gap < count ? $"下一轮间距 {gap}" : "扫描完成";
            board.Begin("从左到右按下标排列    /    青色为最新一行",
                $"最后一列的 CPU 目标 {expected}    ·    {next}\n每轮写入 {count} 项    ·    已执行 {rows.Count - 1} 轮");
            board.Heading("逐轮扫描", exclusive ? "不含当前" : "含当前");
            DrawRow(71, "原始输入", input, Gold);
            for (int r = 0; r < rows.Count; r++)
            {
                string label = r == 0 ? "初始行" : $"第 {r} 轮    /    间距 {1 << (r - 1)}";
                DrawRow(149 + 78 * r, label, rows[r], r == rows.Count - 1 ? Mint : Soft);
            }
        }

        private void DrawRow(int y, string title, int[] values, Color color)
        {
            board.Text(20, y, 440, title, Soft, 15);
            for (int i = 0; i < count; i++)
            {
                int x = 20 + 55 * i;
                board.Block(x, y + 31, 51, 39, Slate);
                board.Center(x, y + 33, 51, values[i].ToString(), color, 20);
            }
        }

        protected override void ReleaseResources()
        {
            front?.Release();
            back?.Release();
            front = back = null;
        }
    }
}
