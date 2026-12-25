using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter31
{
    public sealed class MeshBounds : RenderLesson
    {
        private const int MaxSide = 64;
        private readonly uint[] fields = new uint[5];
        private ComputeBuffer columns, args;
        private Mesh mesh;
        private Bounds bounds;
        private int side, profile, mode;

        protected override void Configure()
        {
            if (!SystemInfo.supportsIndirectArgumentsBuffer)
                throw new System.NotSupportedException("当前设备不支持间接参数缓冲区。");
            side = 32;
            profile = 0;
            mode = 0;
            preview.transform.position = new Vector3(7, 9, -10);
            preview.transform.LookAt(new Vector3(0, 1, 0));
            mesh = Cube;
            columns = new ComputeBuffer(MaxSide * MaxSide, 4 * sizeof(float));
            args = new ComputeBuffer(5, sizeof(uint), ComputeBufferType.IndirectArguments);
            material.SetBuffer("_Columns", columns);

            view.Title("31", "整批实例的绘制边界");
            view.Options(0, "方阵边长    /    每格一个立方体", new[] { "16 × 16", "32 × 32", "64 × 64" }, 1,
                i => { side = 16 << i; Build(); });
            view.Options(1, "柱高分布", new[] { "圆环", "山峰", "双峰" }, 0,
                i => { profile = i; Build(); });
            view.Options(2, "整批包围盒    /    只改变 Bounds", new[] { "覆盖方阵", "放大四倍", "移出视野" }, 0,
                i => { mode = i; SetBounds(); });
            Build();
        }

        private void Build()
        {
            int kernel = shader.FindKernel("BuildColumns");
            shader.SetInt("_Side", side);
            shader.SetInt("_Profile", profile);
            shader.SetBuffer(kernel, "_Columns", columns);
            Dispatch1D(kernel, side * side);

            // 网格有索引。每个实例使用子网格 0 的完整索引范围。
            fields[0] = mesh.GetIndexCount(0);
            fields[1] = (uint)(side * side);
            fields[2] = mesh.GetIndexStart(0);
            fields[3] = mesh.GetBaseVertex(0);
            fields[4] = 0;
            args.SetData(fields);
            SetBounds();
        }

        private void SetBounds()
        {
            // 方阵宽、深均为 6，高度在 0 到 2.4 范围内。这里的 size 是全长。
            bounds = new Bounds(new Vector3(0, 1.2f, 0), new Vector3(6, 2.4f, 6));
            if (mode == 1) bounds.size *= 4;
            if (mode == 2) bounds.center += preview.transform.right * 12;

            string state = mode == 0 ? "覆盖方阵" : mode == 1 ? "放大四倍" : "偏移到视野外";
            Show($"整批边界    /    {state}    ·    {fields[1]} 个实例",
                $"索引数 {fields[0]}   ·   实例数 {fields[1]}   ·   起始索引 {fields[2]}\n" +
                $"基顶点 {fields[3]}   ·   起始实例 {fields[4]}   ·   每帧提交 1 次");
        }

        protected override void RenderFrame()
        {
            Graphics.DrawMeshInstancedIndirect(mesh, 0, material, bounds, args, 0, null,
                ShadowCastingMode.Off, false, PreviewLayer, preview, LightProbeUsage.Off);
        }

        protected override void ReleaseLesson()
        {
            columns?.Release();
            args?.Release();
            columns = args = null;
        }
    }
}
