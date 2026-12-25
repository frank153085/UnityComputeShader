using UnityEngine;
using UnityEngine.Rendering;

namespace ComputeShaderTutorial.Chapter30
{
    public sealed class DrawArgs : RenderLesson
    {
        private const int Rings = 8, MaxPerRing = 36;
        private readonly Bounds bounds = new Bounds(Vector3.zero, new Vector3(10, 10, 1));
        private readonly uint[] fields = new uint[4];
        private ComputeBuffer petals, args;
        private int perRing, filter, vertices;

        protected override void Configure()
        {
            if (!SystemInfo.supportsIndirectArgumentsBuffer)
                throw new System.NotSupportedException("当前设备不支持间接参数缓冲区。");
            perRing = 24;
            filter = 0;
            vertices = 6;
            petals = new ComputeBuffer(Rings * MaxPerRing, 4 * sizeof(float), ComputeBufferType.Append);
            args = new ComputeBuffer(4, sizeof(uint), ComputeBufferType.IndirectArguments);
            material.SetBuffer("_Petals", petals);

            view.Title("30", "让 GPU 填写绘制数量");
            view.Options(0, "每环的候选数    /    由内到外共八环", new[] { "12 个", "24 个", "36 个" }, 1,
                i => { perRing = 12 * (i + 1); Rebuild(); });
            view.Options(1, "GPU 筛选    /    环编号为 0 到 7", new[] { "全部", "偶数环", "最外环", "清空" }, 0,
                i => { filter = i; Rebuild(); });
            view.Options(2, "每个实例的形状", new[] { "三角形", "菱形" }, 1,
                i => { vertices = 3 * (i + 1); Rebuild(); });
            Rebuild();
        }

        private void Rebuild()
        {
            // 非索引绘制的四个字段。第二项稍后由 GPU 填写。
            args.SetData(new uint[] { (uint)vertices, 0, 0, 0 });
            petals.SetCounterValue(0);
            int kernel = shader.FindKernel("SelectPetals");
            shader.SetInt("_PerRing", perRing);
            shader.SetInt("_Filter", filter);
            shader.SetBuffer(kernel, "_Selected", petals);
            Dispatch1D(kernel, Rings * perRing);
            ComputeBuffer.CopyCount(petals, args, sizeof(uint));

            // 只为显示数字而回读。RenderFrame 直接使用 GPU 上的 args。
            args.GetData(fields);
            Show($"间接参数    [ {fields[0]},  {fields[1]},  {fields[2]},  {fields[3]} ]",
                $"每实例顶点 {fields[0]}    ·    实例数 {fields[1]} / {Rings * perRing}\n" +
                $"起始顶点 {fields[2]}    ·    起始实例 {fields[3]}");
        }

        protected override void RenderFrame()
        {
            Graphics.DrawProceduralIndirect(material, bounds, MeshTopology.Triangles,
                args, 0, preview, null, ShadowCastingMode.Off, false, PreviewLayer);
        }

        protected override void ReleaseLesson()
        {
            petals?.Release();
            args?.Release();
            petals = args = null;
        }
    }
}
