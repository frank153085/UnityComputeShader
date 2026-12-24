using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter12
{
    public sealed class LifetimeLab : BufferLesson
    {
        private readonly int[] sizes = { 8, 5, 17, 33 };
        private ComputeBuffer buffer;
        private int count, creates, reuses, releases, last;

        protected override void Setup()
        {
            count = 8;
            // 计数保留到组件实例销毁，重新启用后仍可核对。
            view.Title("12", "缓冲区何时需要重建");
            view.Options(0, "有效元素数量    /    选择即运行", new[] { "8", "5", "17", "33" }, 0,
                i => { count = sizes[i]; Run(); });
            view.Options(1, "资源操作", new[] { "再次运行", "释放" }, 0,
                i => { if (i == 0) Run(); else { ReleaseResources(); Show("已停止"); } });
            view.Options(2, "重复测试", new[] { "启停三次" }, 0, i =>
            {
                ReleaseResources();
                for (int k = 0; k < 3; k++) { Execute(); ReleaseResources(); }
                Show("三轮已结束");
            });
            Run();
        }

        private void Run() => Show(Execute() ? "新建缓冲区" : "沿用缓冲区");

        private bool Execute()
        {
            bool allocate = buffer == null || buffer.count < count;
            if (allocate)
            {
                ReleaseResources();
                int capacity = Mathf.NextPowerOfTwo(count);
                buffer = new ComputeBuffer(capacity, sizeof(int));
                creates++;
            }
            else reuses++;

            int kernel = shader.FindKernel("Fill");
            shader.SetBuffer(kernel, "_Values", buffer);
            Dispatch1D(kernel, count);
            // 只读最后一个有效元素。容量之外和未写入的尾部都不访问。
            var sample = new int[1];
            buffer.GetData(sample, 0, count - 1, 1);
            last = sample[0];
            return allocate;
        }

        protected override void ReleaseResources()
        {
            if (buffer == null) return;
            buffer.Release();
            buffer = null;
            releases++;
        }

        private void Show(string status)
        {
            int capacity = buffer?.count ?? 0;
            board.Begin("青色为有效数据    /    蓝灰色为空闲容量",
                $"创建 − 释放 = {creates - releases}    ·    当前分配 {capacity * sizeof(int)} 字节\n" +
                (buffer == null ? "再次运行时会重新创建" : $"末项回读   [{count - 1}] = {last}"));
            board.Heading("缓冲区占用", status);
            board.Text(20, 84, 440, $"有效 {((buffer == null) ? 0 : count)}    /    容量 {capacity}", Color.white, 22);
            for (int i = 0; i < 64; i++)
                board.Block(20 + 27.6f * (i % 16), 141 + 31 * (i / 16), 24, 26,
                    i >= capacity ? Ink : i < count ? Mint : Line);
            int[] totals = { creates, reuses, releases };
            string[] labels = { "创建", "复用", "释放" };
            for (int i = 0; i < 3; i++)
            {
                int x = 20 + i * 149;
                board.Block(x, 303, 141, 141, Slate);
                board.Center(x, 320, 141, labels[i], Soft);
                board.Center(x, 363, 141, totals[i].ToString(), i == 2 ? Gold : Mint, 38);
            }
        }
    }
}
