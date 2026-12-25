using System;
using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter32
{
    public sealed class GroupArgs : BufferLesson
    {
        private readonly int[] values =
        {
            17, 4, 12, 21, 2, 8, 19, 13,
             9, 23, 5, 11, 18, 16, 3, 22,
            14, 7, 24, 1, 10, 20, 6, 15
        };
        private readonly int[] thresholds = { 1, 9, 16, 25 };
        private readonly uint[] fields = new uint[3], length = new uint[1];
        private ComputeBuffer input, selected, counter, args, output;
        private int threshold, width, groups, matches;
        private bool indirect;
        private int[] squares;

        protected override void Setup()
        {
            if (!SystemInfo.supportsIndirectArgumentsBuffer)
                throw new NotSupportedException("当前设备不支持间接参数缓冲区。");
            int n = values.Length;
            input = new ComputeBuffer(n, sizeof(int));
            selected = new ComputeBuffer(n, sizeof(uint), ComputeBufferType.Append);
            counter = new ComputeBuffer(1, sizeof(uint), ComputeBufferType.Raw);
            args = new ComputeBuffer(3, sizeof(uint), ComputeBufferType.IndirectArguments);
            output = new ComputeBuffer(n, sizeof(int));
            input.SetData(values);
            squares = new int[n];

            threshold = 16;
            width = 8;
            indirect = true;
            view.Title("32", "让 GPU 决定调度规模");
            view.Options(0, "筛选    /    保留大于等于阈值的数", new[] { "1", "9", "16", "25" }, 2,
                i => { threshold = thresholds[i]; Run(); });
            view.Options(1, "求平方    /    每组线程数", new[] { "4 个", "8 个" }, 1,
                i => { width = 4 << i; Run(); });
            view.Options(2, "最后一次调度    /    比较启动范围", new[] { "按需调度", "全量调度" }, 0,
                i => { indirect = i == 0; Run(); });
            Run();
        }

        private void Run()
        {
            // 先保留原下标。计数复制到单独的缓冲区，不经过 CPU。
            selected.SetCounterValue(0);
            int filter = shader.FindKernel("SelectItems");
            shader.SetInt("_Threshold", threshold);
            shader.SetBuffer(filter, "_Values", input);
            shader.SetBuffer(filter, "_Selected", selected);
            shader.SetBuffer(filter, "_Squares", output);
            Dispatch1D(filter, values.Length);
            ComputeBuffer.CopyCount(selected, counter, 0);

            // 读取的是目标入口声明的组宽，无需回读本轮命中数。
            int square = shader.FindKernel(width == 4 ? "Square4" : "Square8");
            shader.GetKernelThreadGroupSizes(square, out uint threads, out _, out _);
            int build = shader.FindKernel("BuildGroups");
            shader.SetInt("_Width", (int)threads);
            shader.SetBuffer(build, "_Length", counter);
            shader.SetBuffer(build, "_Args", args);
            shader.Dispatch(build, 1, 1, 1);

            shader.SetBuffer(square, "_Values", input);
            shader.SetBuffer(square, "_Length", counter);
            shader.SetBuffer(square, "_Indices", selected);
            shader.SetBuffer(square, "_Squares", output);
            if (indirect)
                shader.DispatchIndirect(square, args, 0);
            else
                Dispatch1D(square, values.Length);

            // 两条路径都提交完最后一次计算后，才为面板回读。
            counter.GetData(length);
            args.GetData(fields);
            output.GetData(squares);
            groups = indirect ? (int)fields[0] : (values.Length + width - 1) / width;
            matches = 0;
            for (int i = 0; i < values.Length; i++)
            {
                int expected = values[i] >= threshold ? values[i] * values[i] : 0;
                if (squares[i] == expected) matches++;
            }
            Show();
        }

        private void Show()
        {
            int kept = (int)length[0], launched = groups * width;
            string source = indirect ? "使用" : "仅对照";
            board.Begin("青色执行求平方，橙色提前退出，深色未启动",
                $"GPU 参数 [ {fields[0]}, {fields[1]}, {fields[2]} ]    ·    {source}\n" +
                $"实际 {groups} 组 × {width}    ·    有效 {kept}    ·    退出 {launched - kept}");
            board.Heading("按原下标写回平方", $"一致 {matches} / {values.Length}");
            board.Text(20, 67, 440, "上行是输入，下行是结果    /    横线表示未写入", Soft, 16);
            for (int i = 0; i < values.Length; i++)
            {
                int x = 20 + (i % 8) * 55, y = 105 + (i / 8) * 66;
                bool hit = values[i] >= threshold;
                board.Block(x, y, 51, 60, hit ? Slate : Ink);
                board.Center(x, y - 2, 51, values[i].ToString(), hit ? Color.white : Soft, 16);
                int expected = hit ? values[i] * values[i] : 0;
                board.Center(x, y + 24, 51, squares[i] == 0 ? "—" : squares[i].ToString(),
                    squares[i] != expected ? Gold : hit ? Mint : Line);
            }

            board.Text(20, 311, 440, "最后一轮的线程编号    /    竖线分隔线程组", Soft, 16);
            for (int i = 0; i < values.Length; i++)
            {
                int x = 24 + 18 * i;
                if (i % width == 0)
                {
                    if (i != 0) board.Block(x - 2, 353, 1, 64, Soft);
                    board.Center(x, 387, width * 18 - 4, $"组 {i / width}",
                        i < launched ? Color.white : Soft, 15);
                }
                board.Block(x, 355, 14, 27, i < kept ? Mint : i < launched ? Gold : Line);
            }
            board.Text(20, 427, 440, $"启动 {launched} / {values.Length} 个线程    ·    未启动 {values.Length - launched} 个",
                Color.white, 18);
        }

        protected override void ReleaseResources()
        {
            input?.Release();
            selected?.Release();
            counter?.Release();
            args?.Release();
            output?.Release();
            input = selected = counter = args = output = null;
        }
    }
}
