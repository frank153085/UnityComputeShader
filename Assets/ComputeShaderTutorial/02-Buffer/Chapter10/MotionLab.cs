using UnityEngine;
using static ComputeShaderTutorial.LessonBoard;

namespace ComputeShaderTutorial.Chapter10
{
    public sealed class MotionLab : BufferLesson
    {
        private const int Count = 20;
        private readonly Vector4[] initial = new Vector4[Count];
        private readonly Vector4[] moved = new Vector4[Count];
        private ComputeBuffer source, destination;
        private int steps, direction;

        protected override void Setup()
        {
            steps = 1;
            direction = 1;
            for (int i = 0; i < Count; i++)
            {
                // xy 是初始位置，zw 是每步位移。用同一条记录传递四个数。
                initial[i] = new Vector4(70 + 85 * (i % 5), 56 + 84 * (i / 5),
                    6 + 2 * (i % 3), i % 2 == 0 ? 6 : -6);
            }
            source = new ComputeBuffer(Count, 4 * sizeof(float));
            destination = new ComputeBuffer(Count, 4 * sizeof(float));
            source.SetData(initial);

            view.Title("10", "批量移动二十个物体");
            view.Options(0, "从起点走几步", new[] { "0 步", "1 步", "4 步" }, 1,
                i => { steps = i == 2 ? 4 : i; Move(); });
            view.Options(1, "方向", new[] { "正向", "反向" }, 0,
                i => { direction = i == 0 ? 1 : -1; Move(); });
            view.Options(2, "对照只读数据", new[] { "检查输入" }, 0, i => CheckSource());
            Move();
        }

        private void Move()
        {
            int kernel = shader.FindKernel("Move");
            shader.SetBuffer(kernel, "_Initial", source);
            shader.SetBuffer(kernel, "_Moved", destination);
            shader.SetInt("_Steps", steps * direction);
            Dispatch1D(kernel, Count);
            destination.GetData(moved);
            Show("20 个位置");
        }

        private void CheckSource()
        {
            var check = new Vector4[Count];
            source.GetData(check);
            int matches = 0;
            for (int i = 0; i < Count; i++)
                if (check[i].Equals(initial[i])) matches++;
            Show($"输入一致   {matches} / {Count}");
        }

        private void Show(string status)
        {
            Vector4 p = initial[0], q = moved[0];
            board.Begin("橙色为起点    /    青色为输出    /    每格 20 单位",
                $"物体 0    ·    起点 ({p.x}, {p.y})    ·    速度 ({p.z}, {p.w})\n步数 {steps * direction}    ·    输出 ({q.x}, {q.y})");
            board.Heading("位置与位移", status);
            for (int i = 0; i <= 22; i++) board.Block(20 + 20 * i, 80, 1, 380, Line);
            for (int i = 0; i <= 19; i++) board.Block(20, 80 + 20 * i, 440, 1, Line);
            for (int i = 0; i < Count; i++)
            {
                Vector4 a = initial[i], b = moved[i];
                for (int k = 1; k < steps; k++)
                    board.Block(a.x + a.z * k * direction - 2, 458 - a.y - a.w * k * direction, 4, 4, Soft);
                board.Block(a.x - 5, 455 - a.y, 10, 10, Gold);
                board.Block(b.x - 8, 452 - b.y, 16, 16, Mint);
                // 编号放在运动方向的外侧，防止四步后与相邻行的方块重叠。
                float labelX = b.x + (direction > 0 ? 8 : -30);
                board.Center(labelX, 445 - b.y, 22, i.ToString(), Color.white, 14);
            }
        }

        protected override void ReleaseResources()
        {
            source?.Release();
            destination?.Release();
            source = destination = null;
        }
    }
}
