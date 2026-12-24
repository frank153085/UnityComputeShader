using UnityEngine;
using UnityEngine.Rendering;
using Stopwatch = System.Diagnostics.Stopwatch;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter13
{
    public sealed class ReadbackLab : BufferLesson
    {
        private struct Sample
        {
            public int count, frames, last;
            public double milliseconds;
        }

        private readonly int[] sizes = { 64, 65536, 1048576 };
        private int selected, submittedFrame;
        private ComputeBuffer buffer;
        private AsyncGPUReadbackRequest request;
        private bool pending;
        private Sample sync, asyncSample;

        protected override void Setup()
        {
            selected = 1;
            sync = asyncSample = default;
            view.Title("13", "数据何时回到 CPU");
            view.Options(0, "下一轮元素数量", new[] { "64", "65 536", "1 048 576" }, selected,
                i => { selected = i; });
            view.Options(1, "发起一次回读", new[] { "同步", "异步" }, 0, i => Run(i == 1));
            view.Options(2, "对照实验", new[] { "两种各一次" }, 0, i =>
            {
                if (pending) return;
                Run(false);
                Run(true);
            });
            Run(false);
        }

        private void Run(bool useAsync)
        {
            if (pending) return; // 同一时刻最多一份请求，期间不改动源数据。
            if (useAsync && !SystemInfo.supportsAsyncGPUReadback)
            {
                Show("设备不支持异步回读");
                return;
            }

            int count = sizes[selected];
            if (buffer == null || buffer.count != count)
            {
                buffer?.Release();
                buffer = new ComputeBuffer(count, sizeof(int));
            }
            int kernel = shader.FindKernel("Sequence");
            shader.SetBuffer(kernel, "_Values", buffer);
            Dispatch1D(kernel, count);

            // 只测回读 API 在调用线程上的耗时，不包含数组分配和界面绘制。
            if (useAsync)
            {
                submittedFrame = Time.frameCount;
                var timer = Stopwatch.StartNew();
                request = AsyncGPUReadback.Request(buffer);
                timer.Stop();
                pending = true;
                asyncSample = new Sample { count = count, milliseconds = timer.Elapsed.TotalMilliseconds };
                Show("等待异步结果");
            }
            else
            {
                var values = new int[count];
                var timer = Stopwatch.StartNew();
                buffer.GetData(values);
                timer.Stop();
                sync = new Sample { count = count, milliseconds = timer.Elapsed.TotalMilliseconds,
                                    last = values[count - 1] };
                Show("同步完成");
            }
        }

        private void Update()
        {
            if (!pending || !request.done) return;
            pending = false;
            if (request.hasError)
            {
                asyncSample = default;
                Show("异步请求失败");
                return;
            }
            // 请求拥有数据。本帧取出需要保留的值，不能把这个视图存到下一帧。
            var data = request.GetData<int>();
            asyncSample.last = data[data.Length - 1];
            asyncSample.frames = Time.frameCount - submittedFrame;
            Show("异步完成");
        }

        protected override void ReleaseResources()
        {
            if (pending && !request.done) request.WaitForCompletion();
            pending = false;
            buffer?.Release();
            buffer = null;
        }

        private void Show(string status)
        {
            board.Begin("每张卡保留最近一次结果    /    比较时请确认数量相同",
                "调用耗时只测 CPU 端的 API 调用\n异步等待期间只可预选下轮数量");
            board.Heading("回读记录", status);
            Card(82, "GetData", sync, Gold, false);
            Card(274, "AsyncGPUReadback", asyncSample, Mint, pending);
        }

        private void Card(int y, string name, Sample sample, Color color, bool waiting)
        {
            board.Block(20, y, 440, 173, Slate);
            board.Block(20, y, 5, 173, color);
            board.Text(42, y + 10, 410, name, color, 20);
            if (sample.count == 0)
            {
                board.Text(42, y + 78, 390, "点击「异步」发起请求", Soft);
                return;
            }
            board.Text(42, y + 50, 400, $"{sample.milliseconds:F4} ms", Color.white, 30);
            board.Text(42, y + 107, 415, waiting ? "已提交，结果尚未读取" :
                $"相隔 {sample.frames} 帧    /    {sample.count} 项    /    末项 {sample.last}", Soft, 16);
        }
    }
}
