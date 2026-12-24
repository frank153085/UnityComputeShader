using UnityEngine;
using System.Runtime.InteropServices;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter11
{
    public sealed class LayoutLab : BufferLesson
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Item
        {
            public Vector4 position;
            public Vector4 velocity;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Reversed
        {
            public Vector4 velocity;
            public Vector4 position;
        }

        private int mode, index;

        protected override void Setup()
        {
            mode = index = 0;
            view.Title("11", "读懂结构体的字节布局");
            view.Options(0, "候选布局", new[] { "正确", "步长 28", "字段对调" }, 0,
                i => { mode = i; Inspect(); });
            view.Options(1, "记录下标", new[] { "记录 0", "记录 1" }, 0,
                i => { index = i; Inspect(); });
            view.Options(2, "检查通过后才允许调度", new[] { "重新检查" }, 0, i => Inspect());
            Inspect();
        }

        private void Inspect()
        {
            var type = mode == 2 ? typeof(Reversed) : typeof(Item);
            int size = Marshal.SizeOf(type);
            int pos = Marshal.OffsetOf(type, "position").ToInt32();
            int vel = Marshal.OffsetOf(type, "velocity").ToInt32();
            int stride = mode == 1 ? 28 : size;
            // 与 LayoutLab.compute 的两段 float4 逐项对照。错误配置仅用于演示。
            bool valid = stride == size && size == 32 && pos == 0 && vel == 16;
            string report = valid ? Run(stride) : stride != size
                ? "步长不足，记录会重叠 4 字节" : "大小相同，但两个字段的位置颠倒";

            board.Begin("每段色块 16 字节    /    地址从 0 开始",
                $"C# 大小 {size} B    ·    候选步长 {stride} B\nposition 偏移 {pos}    ·    velocity 偏移 {vel}");
            board.Heading("记录 " + index + "   /   字节地址", valid ? "已提交" : "已拦截");
            DrawRecord(88, "HLSL 期望", 32, 0, 16);
            DrawRecord(226, "C# 候选", stride, pos, vel);
            board.Block(20, 376, 440, 75, Slate);
            board.Center(20, 393, 440, report, valid ? Mint : Gold, 19);
        }

        private void DrawRecord(int y, string title, int stride, int pos, int vel)
        {
            int start = index * stride;
            board.Text(20, y, 440, $"{title}    /    起点 {start}    ·    下一条 {start + stride}", Soft);
            DrawField(y + 43, "position", start, pos, Mint);
            DrawField(y + 43, "velocity", start, vel, Blue);
            if (stride < 32) board.Block(20 + 13.75f * stride, y + 108, 13.75f * (32 - stride), 5, Gold);
        }

        private void DrawField(int y, string label, int start, int offset, Color color)
        {
            float x = 20 + offset * 13.75f;
            board.Block(x, y, 218, 62, color);
            board.Center(x, y + 13, 218, $"{label}   {start + offset}–{start + offset + 15}", Ink);
        }

        private string Run(int stride)
        {
            var items = new[] {
                new Item { position = new Vector4(10, 20, 0, 1), velocity = new Vector4(1, 2, 0, 0) },
                new Item { position = new Vector4(30, 40, 0, 1), velocity = new Vector4(-3, 4, 0, 0) }
            };
            using (var input = new ComputeBuffer(items.Length, stride))
            using (var output = new ComputeBuffer(items.Length, 16))
            {
                int kernel = shader.FindKernel("Inspect");
                input.SetData(items);
                shader.SetBuffer(kernel, "_Items", input);
                shader.SetBuffer(kernel, "_Result", output);
                Dispatch1D(kernel, items.Length);
                var result = new Vector4[items.Length];
                output.GetData(result);
                return $"GPU   position + velocity = ({result[index].x}, {result[index].y})";
            }
        }
    }
}
