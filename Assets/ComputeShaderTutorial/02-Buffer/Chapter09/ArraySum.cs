using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter09
{
    public sealed class ArraySum : BufferLesson
    {
        private readonly int[] lengths = { 8, 9, 17 };
        private int count, offset, groups, threads, matches;
        private bool tail;
        private int[] a, b, result;

        protected override void Setup()
        {
            count = 8;
            offset = 0;
            tail = false;
            view.Title("09", "两个数组逐项相加");
            view.Options(0, "元素数量", new[] { "8", "9", "17" }, 0,
                i => { count = lengths[i]; Add(); });
            view.Options(1, "B 数组的偏移", new[] { "+0", "+10" }, 0,
                i => { offset = 10 * i; Add(); });
            view.Options(2, "查看数据   /   最多九行", new[] { "开头", "末尾" }, 0,
                i => { tail = i == 1; Show(); });
            Add();
        }

        private void Add()
        {
            a = new int[count];
            b = new int[count];
            result = new int[count];
            for (int i = 0; i < count; i++)
            {
                a[i] = i + 1;
                b[i] = 2 * i + offset;
            }

            // 先用短生命周期的缓冲区讲清一次完整往返。第 12 章再学习复用。
            using (var inputA = new ComputeBuffer(count, sizeof(int)))
            using (var inputB = new ComputeBuffer(count, sizeof(int)))
            using (var output = new ComputeBuffer(count, sizeof(int)))
            {
                inputA.SetData(a);
                inputB.SetData(b);
                int kernel = shader.FindKernel("Add");
                shader.SetBuffer(kernel, "_A", inputA);
                shader.SetBuffer(kernel, "_B", inputB);
                shader.SetBuffer(kernel, "_Sum", output);
                shader.SetInt("_Count", count);
                shader.GetKernelThreadGroupSizes(kernel, out uint x, out _, out _);
                threads = (int)x;
                groups = Mathf.CeilToInt(count / (float)threads);
                shader.Dispatch(kernel, groups, 1, 1);
                output.GetData(result);
            }

            matches = 0;
            for (int i = 0; i < count; i++)
                if (result[i] == a[i] + b[i]) matches++;
            Show();
        }

        private void Show()
        {
            int start = tail ? Mathf.Max(0, count - 9) : 0;
            board.Begin("按下标比较    /    高亮行来自最后一个线程组",
                $"Dispatch ({groups}, 1, 1)    ·    每组 {threads} 个线程\n覆盖 {groups * threads} 个位置    ·    提前返回 {groups * threads - count} 个线程");
            board.Heading("A + B   /   逐项核对", $"一致   {matches} / {count}");
            string[] labels = { "下标", "A", "B", "GPU", "CPU" };
            for (int col = 0; col < 5; col++) board.Center(15 + col * 90, 68, 90, labels[col], Soft, 16);
            for (int i = start; i < Mathf.Min(start + 9, count); i++)
            {
                int y = 105 + (i - start) * 40;
                board.Block(14, y, 452, 36, i / threads == groups - 1 ? Line : Slate);
                int[] row = { i, a[i], b[i], result[i], a[i] + b[i] };
                for (int col = 0; col < row.Length; col++)
                    board.Center(15 + col * 90, y, 90, row[col].ToString(),
                        col == 3 ? (row[3] == row[4] ? Mint : Gold) : col == 0 ? Soft : Color.white, 19);
            }
        }
    }
}
