using UnityEngine;

namespace ComputeShaderTutorial.Chapter34
{
    public sealed class FullDraw : RenderLesson
    {
        private const int MaxSide = 17;
        private readonly uint[] fields = new uint[5];
        private Mesh mesh;
        private ComputeBuffer gems, visible, args;
        private int side, phase;
        private bool overhead;

        protected override void Configure()
        {
            DrivenCommon.CheckSupport();
            mesh = DrivenCommon.Gem(8);
            gems = new ComputeBuffer(MaxSide * MaxSide, 4 * sizeof(float));
            visible = new ComputeBuffer(MaxSide * MaxSide, sizeof(uint), ComputeBufferType.Append);
            args = DrivenCommon.Arguments(mesh);
            material.SetBuffer("_Gems", gems);
            material.SetBuffer("_Visible", visible);
            side = 13;
            phase = 0;
            overhead = false;
            view.Title("34", "建立全量绘制基线");
            view.Options(0, "方阵规模", new[] { "9 × 9", "13 × 13", "17 × 17" }, 1,
                i => { side = 9 + 4 * i; Build(); });
            view.Options(1, "固定波形    /    可重复生成", new[] { "波峰", "平面", "波谷" }, 0,
                i => { phase = i; Build(); });
            view.Options(2, "观察方向", new[] { "斜视", "俯视" }, 0,
                i => { overhead = i == 1; RefreshView(); });
            Build();
        }

        private void Build()
        {
            int kernel = shader.FindKernel("BuildAll");
            visible.SetCounterValue(0);
            shader.SetInt("_Side", side);
            shader.SetInt("_Phase", phase);
            shader.SetBuffer(kernel, "_Gems", gems);
            shader.SetBuffer(kernel, "_Visible", visible);
            Dispatch1D(kernel, side * side);
            ComputeBuffer.CopyCount(visible, args, sizeof(uint));
            args.GetData(fields); // 只为显示数字，绘制直接使用 args。
            RefreshView();
        }

        private void RefreshView()
        {
            DrivenCommon.Overview(preview, side, overhead);
            Show("金色为波峰，蓝色为波谷    /    保留全部实例",
                $"候选 {side * side}    ·    绘制 {fields[1]}    ·    提交 1 次\n" +
                $"每个 {fields[0] / 3} 个三角形    ·    共 {fields[1] * fields[0] / 3} 个");
        }

        protected override void RenderFrame()
        {
            DrivenCommon.Draw(mesh, material, args, PreviewLayer, preview);
        }

        protected override void ReleaseLesson()
        {
            gems?.Release();
            visible?.Release();
            args?.Release();
            gems = visible = args = null;
            if (mesh != null) Destroy(mesh);
            mesh = null;
        }
    }
}
