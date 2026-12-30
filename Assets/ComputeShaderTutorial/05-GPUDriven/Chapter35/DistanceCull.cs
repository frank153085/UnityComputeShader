using UnityEngine;

namespace ComputeShaderTutorial.Chapter35
{
    public sealed class DistanceCull : RenderLesson
    {
        private const int Side = 13, Count = Side * Side;
        private readonly uint[] fields = new uint[5];
        private Mesh mesh;
        private ComputeBuffer gems, visible, args;
        private int radius, centerX;
        private bool cull;

        protected override void Configure()
        {
            DrivenCommon.CheckSupport();
            mesh = DrivenCommon.Gem(8);
            gems = new ComputeBuffer(Count, 4 * sizeof(float));
            visible = new ComputeBuffer(Count, sizeof(uint), ComputeBufferType.Append);
            args = DrivenCommon.Arguments(mesh);
            material.SetBuffer("_Gems", gems);
            material.SetBuffer("_Visible", visible);
            DrivenCommon.Overview(preview, Side, true);
            radius = 4;
            centerX = 0;
            cull = true;
            view.Title("35", "按距离筛选实例");
            view.Options(0, "保留半径    /    包含圆周", new[] { "2", "4", "6" }, 1,
                i => { radius = 2 + 2 * i; Filter(); });
            view.Options(1, "参考点的 X 坐标    /    Z 固定为 0", new[] { "−3", "0", "+3" }, 1,
                i => { centerX = (i - 1) * 3; Filter(); });
            view.Options(2, "距离剔除", new[] { "开启", "关闭看全量" }, 0,
                i => { cull = i == 0; Filter(); });
            Filter();
        }

        private void Filter()
        {
            int kernel = shader.FindKernel("SelectByDistance");
            visible.SetCounterValue(0);
            shader.SetInt("_Side", Side);
            shader.SetInt("_CenterX", centerX);
            shader.SetInt("_Radius2", radius * radius);
            shader.SetInt("_Cull", cull ? 1 : 0);
            shader.SetBuffer(kernel, "_Gems", gems);
            shader.SetBuffer(kernel, "_Visible", visible);
            Dispatch1D(kernel, Count);
            ComputeBuffer.CopyCount(visible, args, sizeof(uint));
            args.GetData(fields);
            material.SetInteger("_Radius2", radius * radius);
            Show("金色在圆心，青色在范围内，灰蓝在范围外",
                $"中心 ({centerX}, 0)    ·    半径平方 {radius * radius}\n" +
                $"候选 {Count}    ·    绘制 {fields[1]}    ·    剔除 {Count - fields[1]}");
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
