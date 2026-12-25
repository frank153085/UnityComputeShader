using System;
using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter24
{
    public sealed class BitonicLab : BufferLesson
    {
        private const int Count = 8, Stages = 6;
        private readonly int[][] samples =
        {
            new[] { 7, 2, 4, 8, 6, 1, 3, 5 },
            new[] { 4, 2, 4, 8, 2, 7, 1, 4 }
        };
        private readonly int[] values = new int[Count];
        private readonly int[] before = new int[Count];
        private readonly int[] expected = new int[Count];
        private ComputeBuffer buffer;
        private int kernel, sample, span, stride, stage;
        private bool descending, playing;
        private float nextTime;

        protected override void Setup()
        {
            kernel = shader.FindKernel("ComparePairs");
            buffer = new ComputeBuffer(Count, sizeof(int));
            sample = 0;
            descending = false;
            view.Title("24", "双调排序的六个阶段", 4);
            view.Options(0, "输入", new[] { "乱序", "重复值" }, 0,
                i => { sample = i; Restart(); });
            view.Options(1, "目标顺序", new[] { "升序", "降序" }, 0,
                i => { descending = i == 1; Restart(); });
            view.Options(2, "手动推进", new[] { "重置", "下一步", "完成" }, 0, i =>
            {
                playing = false;
                if (i == 0) Restart();
                else
                {
                    int target = i == 1 ? Mathf.Min(stage + 1, Stages) : Stages;
                    while (stage < target) Advance();
                    Show();
                }
            });
            view.Options(3, "每秒推进一个阶段", new[] { "自动播放", "暂停" }, 1, i =>
            {
                if (i == 0 && stage == Stages) Restart();
                playing = i == 0;
                nextTime = Time.unscaledTime + 1;
                Show();
            });
            Restart();
        }

        private void Restart()
        {
            playing = false;
            stage = 0;
            span = 2;
            stride = 1;
            Array.Copy(samples[sample], values, Count);
            buffer.SetData(values);
            // 只在 CPU 的独立副本上排序，供最后核对。
            Array.Copy(values, expected, Count);
            Array.Sort(expected);
            if (descending) Array.Reverse(expected);
            Show();
        }

        private void Update()
        {
            if (!playing || Time.unscaledTime < nextTime) return;
            nextTime = Time.unscaledTime + 1;
            Advance();
            Show();
        }

        private void Advance()
        {
            Array.Copy(values, before, Count);
            shader.SetInt("_Span", span);
            shader.SetInt("_Stride", stride);
            shader.SetInt("_Descending", descending ? 1 : 0);
            shader.SetBuffer(kernel, "_Values", buffer);
            Dispatch1D(kernel, Count);
            // 只为展示每一阶段而回读。下一次调度继续使用原缓冲区。
            buffer.GetData(values);
            stage++;
            stride /= 2;
            if (stride == 0)
            {
                span *= 2;
                stride = span / 2;
            }
            if (stage == Stages) playing = false;
        }

        private void Show()
        {
            bool done = stage == Stages;
            int matches = 0;
            for (int i = 0; i < Count; i++) if (values[i] == expected[i]) matches++;
            string info = done ? $"CPU 对照一致 {matches} / {Count}    ·    24 次成对比较"
                : $"下一步    ·    段长 {span}    ·    间距 {stride}";
            board.Begin(done ? "排序结束    /    逐项对照 CPU 排序结果" : "下一步    /    青色段升序    ·    橙色段降序",
                $"已完成 {stage} / {Stages} 个阶段    ·    每阶段 4 对\n{info}");
            board.Heading("柱高表示当前数值", done ? "已完成" : playing ? "播放中" : "等待操作");

            for (int i = 0; i < Count; i++)
            {
                int x = 20 + i * 55;
                bool upward = ((i & span) == 0) != descending;
                Color color = done ? (values[i] == expected[i] ? Mint : Gold) : upward ? Mint : Gold;
                int h = values[i] * 26;
                board.Block(x + 6, 321 - h, 43, h, color);
                board.Center(x, 282 - h, 55, values[i].ToString(), Color.white, 20);
                board.Center(x, 323, 55, i.ToString(), Soft, 15);
            }
            board.Block(20, 321, 440, 1, Line);
            board.Text(20, 365, 440, stage == 0 ? "初始输入" : "上一步的数值", Soft, 16);
            for (int i = 0; i < Count; i++)
            {
                int old = stage == 0 ? values[i] : before[i];
                int x = 20 + i * 55;
                board.Block(x + 2, 403, 51, 44, Slate);
                board.Center(x, 408, 55, old.ToString(), old == values[i] ? Soft : Color.white);
            }
        }

        protected override void ReleaseResources()
        {
            playing = false;
            buffer?.Release();
            buffer = null;
        }
    }
}
