using UnityEngine;
using System.Collections.Generic;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter14
{
    public sealed class FilterStack : BufferLesson
    {
        private readonly int[] values = { 7, 2, 9, 4, 1, 8, 6, 0, 5, 3 };
        private readonly int[] thresholds = { 0, 5, 9, 10 };
        private readonly List<int> taken = new List<int>();
        private int threshold, remaining;
        private ComputeBuffer input, selected, counter, output;

        protected override void Setup()
        {
            threshold = 5;
            int capacity = values.Length;
            input = new ComputeBuffer(capacity, sizeof(int));
            selected = new ComputeBuffer(capacity, sizeof(int), ComputeBufferType.Append);
            counter = new ComputeBuffer(1, sizeof(int), ComputeBufferType.Raw);
            output = new ComputeBuffer(capacity, sizeof(int));
            input.SetData(values);
            view.Title("14", "筛选与取出元素");
            view.Options(0, "保留大于等于阈值的数", new[] { "0", "5", "9", "10" }, 1,
                i => { threshold = thresholds[i]; Filter(); });
            view.Options(1, "从筛选结果中消费", new[] { "取一个", "取全部" }, 0,
                i => Take(i == 0 ? 1 : remaining));
            view.Options(2, "重新填充", new[] { "清零并筛选" }, 0, i => Filter());
            Filter();
        }

        private void Filter()
        {
            taken.Clear();
            selected.SetCounterValue(0);
            int kernel = shader.FindKernel("Filter");
            shader.SetInt("_Threshold", threshold);
            shader.SetBuffer(kernel, "_Input", input);
            shader.SetBuffer(kernel, "_Append", selected);
            Dispatch1D(kernel, values.Length);
            remaining = ReadCount();
            Show();
        }

        private int ReadCount()
        {
            // 将隐藏的计数器复制到独立的 4 字节缓冲区，再取回一个整数。
            ComputeBuffer.CopyCount(selected, counter, 0);
            var value = new int[1];
            counter.GetData(value);
            return value[0];
        }

        private void Take(int requested)
        {
            int count = Mathf.Min(requested, remaining);
            if (count == 0) return;
            int kernel = shader.FindKernel("Take");
            shader.SetBuffer(kernel, "_Consume", selected);
            shader.SetBuffer(kernel, "_Output", output);
            Dispatch1D(kernel, count);
            var batch = new int[count];
            output.GetData(batch, 0, 0, count);
            taken.AddRange(batch);
            remaining = ReadCount();
            Show();
        }

        private void Show()
        {
            board.Begin("青色为命中值    /    橙色按输出槽位显示",
                $"容量 {values.Length}    ·    已取 {taken.Count}    ·    剩余 {remaining}\n并行处理不保证取出顺序");
            board.Heading("数据筛选", $"阈值 ≥ {threshold}");
            board.Text(20, 80, 430, "原始输入    /    按条件标色", Soft);
            board.Text(20, 198, 430, "GPU 计数器    /    剩余 " + remaining, Soft);
            board.Text(20, 318, 430, "已取出的值    /    " + taken.Count, Soft);
            for (int i = 0; i < values.Length; i++)
            {
                int x = 20 + i * 44;
                bool hit = values[i] >= threshold;
                board.Block(x, 129, 40, 48, hit ? Mint : Slate);
                board.Center(x, 136, 40, values[i].ToString(), hit ? Ink : Soft);
                board.Block(x, 247, 40, 44, i < remaining ? Blue : Slate);
                board.Block(x, 367, 40, 48, i < taken.Count ? Gold : Slate);
                if (i < taken.Count) board.Center(x, 374, 40, taken[i].ToString(), Ink);
            }
        }

        protected override void ReleaseResources()
        {
            input?.Release();
            selected?.Release();
            counter?.Release();
            output?.Release();
            input = selected = counter = output = null;
        }
    }
}
